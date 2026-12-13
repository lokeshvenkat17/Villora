using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Villora.Api.Persistence;
using Villora.Modules.Geography.Domain;
using Villora.Modules.Geography.Import;
using Villora.Tests.Fixtures;

namespace Villora.IntegrationTests.Geography;

/// <summary>
/// Migration + promotion against real PostgreSQL (never SQLite). One container for the class, a fresh database
/// per test. Locally the tests skip without a container runtime; in CI (CI=true) a missing runtime fails.
/// </summary>
public sealed class ReferencePromoterTests : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;
    private readonly List<SyntheticLgd> _fixtures = [];

    public async ValueTask InitializeAsync()
    {
        PostgreSqlContainer? container = null;
        try
        {
            container = new PostgreSqlBuilder("postgres:19-alpine").Build();
            await container.StartAsync(TestContext.Current.CancellationToken);
            _postgres = container;
        }
        catch (Exception) when (Environment.GetEnvironmentVariable("CI") != "true")
        {
            if (container is not null)
            {
                await container.DisposeAsync();
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        foreach (var f in _fixtures)
        {
            f.Dispose();
        }

        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private SyntheticLgd Fixture()
    {
        var f = new SyntheticLgd();
        _fixtures.Add(f);
        return f;
    }

    /// <summary>Creates an empty database, applies all migrations through the real migration path, returns a factory.</summary>
    private async Task<Func<VilloraDbContext>> NewDatabaseAsync()
    {
        if (_postgres is null)
        {
            Assert.Skip("No container runtime available. Start Docker (or a compatible runtime) to run this test.");
        }

        var name = "geo_" + Guid.NewGuid().ToString("N");
        await using (var admin = new NpgsqlConnection(_postgres.GetConnectionString()))
        {
            await admin.OpenAsync(Ct);
            await using var cmd = new NpgsqlCommand($"CREATE DATABASE {name}", admin);
            await cmd.ExecuteNonQueryAsync(Ct);
        }

        var cs = new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString()) { Database = name }.ConnectionString;
        VilloraDbContext Create() => new(new DbContextOptionsBuilder<VilloraDbContext>()
            .UseNpgsql(cs, o => o.MigrationsAssembly(typeof(VilloraDbContext).Assembly.GetName().Name)).Options);
        await using (var db = Create())
        {
            await db.Database.MigrateAsync(Ct);
        }

        return Create;
    }

    private static PromotionRequest Request(LgdSnapshot s, Guid? expectedBase) =>
        new(expectedBase, s.Fingerprint, "test-operator", "integration test", "corr-test");

    private static LgdSnapshot Snapshot(SyntheticLgd f) => LgdSnapshotBuilder.Build(f.Write(), SyntheticLgd.StateCode);

    private static async Task<PromotionResult> PromoteAsync(Func<VilloraDbContext> db, LgdSnapshot s, Guid? expectedBase, bool dryRun = false)
    {
        await using var ctx = db();
        return await ReferencePromoter.PromoteAsync(ctx, s, Request(s, expectedBase), TimeProvider.System, dryRun, Ct);
    }

    [Fact]
    public async Task Initial_promotion_loads_the_full_hierarchy_and_coverage()
    {
        var db = await NewDatabaseAsync();
        var snapshot = Snapshot(Fixture());

        var result = await PromoteAsync(db, snapshot, expectedBase: null);

        Assert.Equal("promoted", result.Outcome);
        Assert.Equal("initial", result.Kind);
        Assert.Equal(1, result.Sequence);
        await using var ctx = db();
        Assert.Equal(1, await ctx.Set<GeoState>().CountAsync(Ct));
        Assert.Equal(2, await ctx.Set<District>().CountAsync(Ct));
        Assert.Equal(3, await ctx.Set<SubDistrict>().CountAsync(Ct));
        Assert.Equal(5, await ctx.Set<RevenueVillage>().CountAsync(Ct));
        Assert.Equal(5, await ctx.Set<LocalBody>().CountAsync(Ct));
        Assert.Equal(5, await ctx.Set<VillageLocalBodyCoverage>().CountAsync(Ct));
        Assert.Equal(6, await ctx.Set<ImportSourceFile>().CountAsync(Ct));
        Assert.Equal(result.RevisionId, (await ctx.Set<ReferenceHead>().SingleAsync(Ct)).RevisionId);
        Assert.Equal(0, await ctx.Set<EntityChange>().CountAsync(Ct));

        // Hierarchy and typing are intact in the database.
        var village = await ctx.Set<RevenueVillage>().SingleAsync(v => v.LgdCode == "700002", Ct);
        var mandal = await ctx.Set<SubDistrict>().SingleAsync(s => s.Id == village.SubDistrictId, Ct);
        Assert.Equal("8001", mandal.LgdCode);
        Assert.Equal(2, await ctx.Set<VillageLocalBodyCoverage>().CountAsync(c => c.VillageId == village.Id, Ct));
        var gp = await ctx.Set<LocalBody>().SingleAsync(b => b.LgdCode == "500001", Ct);
        var mp = await ctx.Set<LocalBody>().SingleAsync(b => b.Id == gp.ParentLocalBodyId, Ct);
        Assert.Equal("2", mp.BodyTypeCode);
        Assert.Equal("telugu", (await ctx.Set<RevenueVillage>().SingleAsync(v => v.LgdCode == "700001", Ct)).NameLocalScript);
        // The unmapped village exists with no coverage edge.
        var unmapped = await ctx.Set<RevenueVillage>().SingleAsync(v => v.LgdCode == "700004", Ct);
        Assert.False(await ctx.Set<VillageLocalBodyCoverage>().AnyAsync(c => c.VillageId == unmapped.Id, Ct));
    }

    [Fact]
    public async Task Re_running_the_same_files_is_a_no_op_that_returns_the_recorded_revision()
    {
        var db = await NewDatabaseAsync();
        var snapshot = Snapshot(Fixture());
        var first = await PromoteAsync(db, snapshot, null);

        var again = await PromoteAsync(db, Snapshot(Fixture()), expectedBase: null);

        Assert.Equal("already_current", again.Outcome);
        Assert.Equal(first.RevisionId, again.RevisionId);
        await using var ctx = db();
        Assert.Equal(1, await ctx.Set<ImportRevision>().CountAsync(Ct));
        Assert.Equal(5, await ctx.Set<RevenueVillage>().CountAsync(Ct));
    }

    [Fact]
    public async Task Dry_run_reports_changes_and_writes_nothing()
    {
        var db = await NewDatabaseAsync();

        var result = await PromoteAsync(db, Snapshot(Fixture()), null, dryRun: true);

        Assert.Equal("dry_run", result.Outcome);
        Assert.Equal(5, result.Entities["village"].Added);
        await using var ctx = db();
        Assert.Equal(0, await ctx.Set<ImportRevision>().CountAsync(Ct));
        Assert.Equal(0, await ctx.Set<RevenueVillage>().CountAsync(Ct));
        Assert.Equal(0, await ctx.Set<ReferenceHead>().CountAsync(Ct));
    }

    [Fact]
    public async Task Rename_move_and_version_change_keep_the_internal_id_and_record_the_change()
    {
        var db = await NewDatabaseAsync();
        var first = await PromoteAsync(db, Snapshot(Fixture()), null);
        Guid originalId;
        await using (var ctx = db())
        {
            originalId = (await ctx.Set<RevenueVillage>().SingleAsync(v => v.LgdCode == "700005", Ct)).Id;
        }

        var changed = Fixture();
        var row = changed.Villages.Single(v => v[5] == "700005");
        row[7] = "Testvaram Renamed";
        row[6] = "3";
        row[3] = "8002"; // moved to another mandal in a different district
        row[1] = "9001";
        row[2] = "Test District A";
        row[4] = "Test Mandal Two";

        var second = await PromoteAsync(db, Snapshot(changed), first.RevisionId);

        Assert.Equal("update", second.Kind);
        Assert.Equal(1, second.Entities["village"].Updated);
        await using (var ctx = db())
        {
            var village = await ctx.Set<RevenueVillage>().SingleAsync(v => v.LgdCode == "700005", Ct);
            Assert.Equal(originalId, village.Id);
            Assert.Equal("Testvaram Renamed", village.NameEn);
            Assert.Equal(3, village.LgdVersion);
            Assert.Equal("8002", (await ctx.Set<SubDistrict>().SingleAsync(s => s.Id == village.SubDistrictId, Ct)).LgdCode);
            var change = await ctx.Set<EntityChange>().SingleAsync(c => c.EntityId == originalId, Ct);
            Assert.Equal("updated", change.ChangeKind);
            Assert.Contains("name_en", change.DetailsJson, StringComparison.Ordinal);
            Assert.Contains("subdistrict", change.DetailsJson, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Omitted_village_is_marked_absent_and_its_edge_ended_never_deleted()
    {
        var db = await NewDatabaseAsync();
        var first = await PromoteAsync(db, Snapshot(Fixture()), null);

        var reduced = Fixture();
        reduced.Villages.RemoveAll(v => v[5] == "700005");
        reduced.Mapping.RemoveAll(m => m.Village == "700005");
        var second = await PromoteAsync(db, Snapshot(reduced), first.RevisionId);

        Assert.Equal(1, second.Entities["village"].Absent);
        Assert.Equal(1, second.Coverage.Ended);
        await using var ctx = db();
        var village = await ctx.Set<RevenueVillage>().SingleAsync(v => v.LgdCode == "700005", Ct);
        Assert.False(village.PresentInSource);
        var edge = await ctx.Set<VillageLocalBodyCoverage>().SingleAsync(c => c.VillageId == village.Id, Ct);
        Assert.Equal(second.RevisionId, edge.EndedInRevisionId);
        // The GP that only covered this village is still a known body (it remains in the PRI export).
        Assert.True((await ctx.Set<LocalBody>().SingleAsync(b => b.LgdCode == "500003", Ct)).PresentInSource);
    }

    [Fact]
    public async Task Rolling_back_by_re_promoting_earlier_files_restores_the_view_and_keeps_history()
    {
        var db = await NewDatabaseAsync();
        var original = Snapshot(Fixture());
        var first = await PromoteAsync(db, original, null);
        var reduced = Fixture();
        reduced.Villages.RemoveAll(v => v[5] == "700005");
        reduced.Mapping.RemoveAll(m => m.Village == "700005");
        var second = await PromoteAsync(db, Snapshot(reduced), first.RevisionId);

        var rollback = await PromoteAsync(db, Snapshot(Fixture()), second.RevisionId);

        Assert.Equal("reapply", rollback.Kind);
        Assert.Equal(3, rollback.Sequence);
        Assert.Equal(1, rollback.Entities["village"].Returned);
        Assert.Equal(1, rollback.Coverage.Added);
        await using var ctx = db();
        var village = await ctx.Set<RevenueVillage>().SingleAsync(v => v.LgdCode == "700005", Ct);
        Assert.True(village.PresentInSource);
        var edges = await ctx.Set<VillageLocalBodyCoverage>().Where(c => c.VillageId == village.Id).ToListAsync(Ct);
        Assert.Equal(2, edges.Count);
        Assert.Single(edges, e => e.EndedInRevisionId is null);
        Assert.Equal(3, await ctx.Set<ImportRevision>().CountAsync(Ct));
        Assert.Equal(5, await ctx.Set<RevenueVillage>().CountAsync(Ct));
    }

    [Fact]
    public async Task Promotion_against_a_stale_base_is_rejected_and_writes_nothing()
    {
        var db = await NewDatabaseAsync();
        var first = await PromoteAsync(db, Snapshot(Fixture()), null);
        var changed = Fixture();
        changed.Villages[0][7] = "Renamed";

        var e = await Assert.ThrowsAsync<PromotionRejectedException>(() => PromoteAsync(db, Snapshot(changed), expectedBase: null));

        Assert.Equal("stale_base", e.Code);
        await using var ctx = db();
        Assert.Equal(first.RevisionId, (await ctx.Set<ReferenceHead>().SingleAsync(Ct)).RevisionId);
        Assert.Equal(1, await ctx.Set<ImportRevision>().CountAsync(Ct));
    }

    [Fact]
    public async Task Files_that_differ_from_the_reviewed_fingerprint_are_rejected()
    {
        var db = await NewDatabaseAsync();
        var snapshot = Snapshot(Fixture());
        await using var ctx = db();

        var e = await Assert.ThrowsAsync<PromotionRejectedException>(() => ReferencePromoter.PromoteAsync(
            ctx, snapshot, Request(snapshot, null) with { ExpectedFingerprint = new string('0', 64) }, TimeProvider.System, dryRun: false, Ct));

        Assert.Equal("fingerprint_mismatch", e.Code);
        Assert.Equal(0, await ctx.Set<ImportRevision>().CountAsync(Ct));
    }

    [Fact]
    public async Task A_snapshot_with_blocking_issues_is_never_promoted()
    {
        var db = await NewDatabaseAsync();
        var broken = Fixture();
        broken.Villages[0][3] = "8999";
        var snapshot = Snapshot(broken);
        Assert.NotEmpty(snapshot.Issues);

        var e = await Assert.ThrowsAsync<PromotionRejectedException>(() => PromoteAsync(db, snapshot, null));

        Assert.Equal("snapshot_has_issues", e.Code);
        await using var ctx = db();
        Assert.Equal(0, await ctx.Set<RevenueVillage>().CountAsync(Ct));
    }

    [Fact]
    public async Task Concurrent_promotions_from_the_same_base_produce_exactly_one_revision()
    {
        var db = await NewDatabaseAsync();
        var first = await PromoteAsync(db, Snapshot(Fixture()), null);
        var a = Fixture();
        a.Villages[0][7] = "Rename A";
        var b = Fixture();
        b.Villages[0][7] = "Rename B";
        var snapA = Snapshot(a);
        var snapB = Snapshot(b);

        var tasks = new[] { snapA, snapB }.Select(async s =>
        {
            try
            {
                return (await PromoteAsync(db, s, first.RevisionId)).Outcome;
            }
            catch (PromotionRejectedException e)
            {
                return e.Code;
            }
        }).ToList();
        var outcomes = await Task.WhenAll(tasks);

        Assert.Single(outcomes, o => o == "promoted");
        Assert.Single(outcomes, o => o == "stale_base");
        await using var ctx = db();
        Assert.Equal(2, await ctx.Set<ImportRevision>().CountAsync(Ct));
    }

    [Fact]
    public async Task Database_constraints_back_up_the_importer()
    {
        var db = await NewDatabaseAsync();
        await PromoteAsync(db, Snapshot(Fixture()), null);
        await using var ctx = db();
        var village = await ctx.Set<RevenueVillage>().AsNoTracking().FirstAsync(Ct);

        // Typed LGD code is unique.
        var duplicate = new RevenueVillage
        {
            Id = Guid.NewGuid(),
            LgdCode = village.LgdCode,
            LgdVersion = 1,
            NameEn = "Dup",
            LgdStatus = "Inhabitant",
            SubDistrictId = village.SubDistrictId,
            FirstSeenRevisionId = village.FirstSeenRevisionId,
        };
        ctx.Add(duplicate);
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync(Ct));
        ctx.ChangeTracker.Clear();

        // A referenced village cannot be deleted: history and coverage protect it.
        var covered = await ctx.Set<VillageLocalBodyCoverage>().AsNoTracking().FirstAsync(Ct);
        await Assert.ThrowsAsync<PostgresException>(() =>
            ctx.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM geo.revenue_villages WHERE id = {covered.VillageId}", Ct));
    }
}
