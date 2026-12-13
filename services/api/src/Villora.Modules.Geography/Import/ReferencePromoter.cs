using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Villora.Modules.Geography.Domain;

namespace Villora.Modules.Geography.Import;

/// <summary>What the operator reviewed. Promotion refuses to run if the database or files no longer match it.</summary>
/// <param name="ExpectedBaseRevisionId">The head the dry run was compared against; null means "no head yet".</param>
/// <param name="ExpectedFingerprint">The snapshot fingerprint shown by the dry run.</param>
public sealed record PromotionRequest(
    Guid? ExpectedBaseRevisionId, string ExpectedFingerprint, string Operator, string Reason, string CorrelationId);

public sealed record ChangeCounts(int Added, int Updated, int Absent, int Returned, int Unchanged);

public sealed record CoverageCounts(int Added, int Ended, int Unchanged);

public sealed record PromotionResult(
    string Outcome,
    Guid RevisionId,
    long Sequence,
    string Kind,
    Guid? BaseRevisionId,
    string Fingerprint,
    IReadOnlyDictionary<string, ChangeCounts> Entities,
    CoverageCounts Coverage);

/// <summary>A promotion the operator must not proceed with. <see cref="Code"/> is stable for scripts and tests.</summary>
public sealed class PromotionRejectedException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>
/// Applies a validated <see cref="LgdSnapshot"/> to the geography tables in one transaction.
/// <list type="bullet">
/// <item>Entities are matched by type and LGD code only, so internal IDs never change across renames, moves or
/// version bumps, and nothing that references a village (memberships, posts) is affected.</item>
/// <item>An entity missing from the snapshot is marked absent, never deleted. A coverage edge missing from the
/// snapshot is ended, never deleted. Every such change is recorded in <c>geo.entity_changes</c>.</item>
/// <item>Re-running the same files against the head that already holds them is a no-op that returns the recorded
/// revision (safe retry). Rolling back means promoting the earlier files again; that creates a new
/// "reapply" revision and keeps all history.</item>
/// </list>
/// </summary>
public static class ReferencePromoter
{
    public static async Task<PromotionResult> PromoteAsync(
        DbContext db, LgdSnapshot snapshot, PromotionRequest request, TimeProvider clock, bool dryRun, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(clock);

        if (snapshot.Issues.Count > 0)
        {
            throw new PromotionRejectedException("snapshot_has_issues", $"The candidate has {snapshot.Issues.Count} blocking issue(s). Fix the source files first.");
        }

        var fingerprint = snapshot.Fingerprint;
        if (!dryRun && !string.Equals(request.ExpectedFingerprint, fingerprint, StringComparison.Ordinal))
        {
            throw new PromotionRejectedException("fingerprint_mismatch", "The files differ from the ones the dry run reviewed. Run a new dry run.");
        }

        if (!dryRun && (string.IsNullOrWhiteSpace(request.Operator) || string.IsNullOrWhiteSpace(request.Reason)))
        {
            throw new PromotionRejectedException("operator_and_reason_required", "Promotion needs an operator name and a reason.");
        }

        var tracking = db.ChangeTracker.AutoDetectChangesEnabled;
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // Serialize promotions. Readers are not blocked. Plain PostgreSQL, no extension needed.
            await db.Database.ExecuteSqlRawAsync("LOCK TABLE geo.reference_heads IN EXCLUSIVE MODE", cancellationToken);

            var head = await db.Set<ReferenceHead>().SingleOrDefaultAsync(h => h.Scope == snapshot.Scope, cancellationToken);
            var headRevision = head is null
                ? null
                : await db.Set<ImportRevision>().AsNoTracking().SingleAsync(r => r.Id == head.RevisionId, cancellationToken);

            if (headRevision is not null && headRevision.Fingerprint == fingerprint)
            {
                await tx.RollbackAsync(cancellationToken);
                return Recorded(headRevision);
            }

            // A dry run reports the current head; a real promotion must match the head the operator reviewed.
            if (!dryRun && head?.RevisionId != request.ExpectedBaseRevisionId)
            {
                throw new PromotionRejectedException(
                    "stale_base",
                    $"The current head is {head?.RevisionId.ToString() ?? "none"}, not the reviewed base {request.ExpectedBaseRevisionId?.ToString() ?? "none"}. Run a new dry run.");
            }

            var now = clock.GetUtcNow();
            var sequence = (await db.Set<ImportRevision>().Where(r => r.Scope == snapshot.Scope)
                .MaxAsync(r => (long?)r.Sequence, cancellationToken) ?? 0) + 1;
            var seenBefore = await db.Set<ImportRevision>()
                .AnyAsync(r => r.Scope == snapshot.Scope && r.Fingerprint == fingerprint, cancellationToken);
            var revision = new ImportRevision
            {
                Id = Guid.CreateVersion7(now),
                Scope = snapshot.Scope,
                Sequence = sequence,
                Fingerprint = fingerprint,
                AdapterVersion = LgdReaders.AdapterVersion,
                BaseRevisionId = head?.RevisionId,
                Kind = head is null ? "initial" : seenBefore ? "reapply" : "update",
                Operator = dryRun ? "(dry run)" : request.Operator.Trim(),
                Reason = dryRun ? "(dry run)" : request.Reason.Trim(),
                CorrelationId = request.CorrelationId,
                PromotedAt = now,
            };
            db.Add(revision);
            foreach (var s in snapshot.Sources)
            {
                db.Add(new ImportSourceFile
                {
                    Id = Guid.CreateVersion7(now),
                    RevisionId = revision.Id,
                    Role = s.Role,
                    FileName = s.FileName,
                    Sha256 = s.Sha256,
                    Bytes = s.Bytes,
                    ReportTitle = s.ReportTitle,
                    GeneratedAsDisplayed = s.GeneratedAsDisplayed,
                });
            }

            await SaveAsync(db, cancellationToken);

            var run = new Reconciler(db, revision.Id, now);
            var counts = new Dictionary<string, ChangeCounts>(StringComparer.Ordinal);

            var state = await ReconcileStateAsync(db, run, snapshot, counts, cancellationToken);
            var districtIds = await ReconcileDistrictsAsync(db, run, snapshot, state.Id, counts, cancellationToken);
            var subIds = await ReconcileSubDistrictsAsync(db, run, snapshot, districtIds, counts, cancellationToken);
            var villageIds = await ReconcileVillagesAsync(db, run, snapshot, subIds, counts, cancellationToken);
            var bodyIds = await ReconcileLocalBodiesAsync(db, run, snapshot, state.Id, counts, cancellationToken);
            var coverage = await ReconcileCoverageAsync(db, run, snapshot, villageIds, bodyIds, cancellationToken);

            revision.SummaryJson = JsonSerializer.Serialize(new { entities = counts, coverage, villagesWithoutLocalBody = snapshot.VillagesWithoutLocalBody });
            db.Entry(revision).State = EntityState.Modified;
            if (head is null)
            {
                db.Add(new ReferenceHead { Scope = snapshot.Scope, RevisionId = revision.Id, UpdatedAt = now });
            }
            else
            {
                head.RevisionId = revision.Id;
                head.UpdatedAt = now;
            }

            await SaveAsync(db, cancellationToken);

            if (dryRun)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            else
            {
                await tx.CommitAsync(cancellationToken);
            }

            return new PromotionResult(dryRun ? "dry_run" : "promoted", revision.Id, sequence, revision.Kind, revision.BaseRevisionId, fingerprint, counts, coverage);
        }
        finally
        {
            db.ChangeTracker.Clear();
            db.ChangeTracker.AutoDetectChangesEnabled = tracking;
        }
    }

    private static PromotionResult Recorded(ImportRevision r)
    {
        using var doc = JsonDocument.Parse(r.SummaryJson);
        var entities = doc.RootElement.TryGetProperty("entities", out var e)
            ? JsonSerializer.Deserialize<Dictionary<string, ChangeCounts>>(e.GetRawText()) ?? []
            : [];
        var coverage = doc.RootElement.TryGetProperty("coverage", out var c)
            ? JsonSerializer.Deserialize<CoverageCounts>(c.GetRawText()) ?? new CoverageCounts(0, 0, 0)
            : new CoverageCounts(0, 0, 0);
        return new PromotionResult("already_current", r.Id, r.Sequence, r.Kind, r.BaseRevisionId, r.Fingerprint, entities, coverage);
    }

    private static async Task SaveAsync(DbContext db, CancellationToken ct)
    {
        db.ChangeTracker.DetectChanges();
        await db.SaveChangesAsync(ct);
    }

    private static async Task<GeoState> ReconcileStateAsync(DbContext db, Reconciler run, LgdSnapshot s, Dictionary<string, ChangeCounts> counts, CancellationToken ct)
    {
        var existing = await db.Set<GeoState>().Where(x => x.LgdCode == s.StateCode).ToListAsync(ct);
        var result = run.Apply(
            "state", existing, [s.State], x => x.Code,
            x => new GeoState { StateOrUt = x.StateOrUt },
            (e, x, d) =>
            {
                Common(e, x.Version, x.NameEn, x.NameLocal, d);
                Set(d, "state_or_ut", e.StateOrUt, x.StateOrUt, v => e.StateOrUt = v!);
                Set(d, "census_2001_code", e.Census2001Code, x.Census2001, v => e.Census2001Code = v);
                Set(d, "census_2011_code", e.Census2011Code, x.Census2011, v => e.Census2011Code = v);
            });
        counts["state"] = result.Counts;
        await SaveAsync(db, ct);
        return result.ByCode[s.StateCode];
    }

    private static async Task<Dictionary<string, Guid>> ReconcileDistrictsAsync(
        DbContext db, Reconciler run, LgdSnapshot s, Guid stateId, Dictionary<string, ChangeCounts> counts, CancellationToken ct)
    {
        var existing = await db.Set<District>().Where(x => x.StateId == stateId).ToListAsync(ct);
        await RejectCodesOwnedElsewhereAsync(db.Set<District>(), existing, s.Districts.Select(x => x.Code), "district", ct);
        var result = run.Apply(
            "district", existing, s.Districts, x => x.Code,
            _ => new District(),
            (e, x, d) =>
            {
                Common(e, x.Version, x.NameEn, x.NameLocal, d);
                Set(d, "state", e.StateId == Guid.Empty ? null : e.StateId.ToString(), stateId.ToString(), _ => e.StateId = stateId);
                Set(d, "census_2001_code", e.Census2001Code, x.Census2001, v => e.Census2001Code = v);
                Set(d, "census_2011_code", e.Census2011Code, x.Census2011, v => e.Census2011Code = v);
            });
        counts["district"] = result.Counts;
        await SaveAsync(db, ct);
        return result.ByCode.ToDictionary(p => p.Key, p => p.Value.Id, StringComparer.Ordinal);
    }

    private static async Task<Dictionary<string, Guid>> ReconcileSubDistrictsAsync(
        DbContext db, Reconciler run, LgdSnapshot s, Dictionary<string, Guid> districtIds, Dictionary<string, ChangeCounts> counts, CancellationToken ct)
    {
        var scopeDistricts = districtIds.Values.ToList();
        var existing = await db.Set<SubDistrict>().Where(x => scopeDistricts.Contains(x.DistrictId)).ToListAsync(ct);
        await RejectCodesOwnedElsewhereAsync(db.Set<SubDistrict>(), existing, s.SubDistricts.Select(x => x.Code), "subdistrict", ct);
        var parentCode = Reverse(districtIds);
        var result = run.Apply(
            "subdistrict", existing, s.SubDistricts, x => x.Code,
            _ => new SubDistrict(),
            (e, x, d) =>
            {
                Common(e, x.Version, x.NameEn, x.NameLocal, d);
                Set(d, "district", parentCode.GetValueOrDefault(e.DistrictId), x.DistrictCode, _ => e.DistrictId = districtIds[x.DistrictCode]);
                Set(d, "census_2001_code", e.Census2001Code, x.Census2001, v => e.Census2001Code = v);
                Set(d, "census_2011_code", e.Census2011Code, x.Census2011, v => e.Census2011Code = v);
            });
        counts["subdistrict"] = result.Counts;
        await SaveAsync(db, ct);
        return result.ByCode.ToDictionary(p => p.Key, p => p.Value.Id, StringComparer.Ordinal);
    }

    private static async Task<Dictionary<string, Guid>> ReconcileVillagesAsync(
        DbContext db, Reconciler run, LgdSnapshot s, Dictionary<string, Guid> subIds, Dictionary<string, ChangeCounts> counts, CancellationToken ct)
    {
        var scopeSubs = subIds.Values.ToList();
        var existing = await db.Set<RevenueVillage>().Where(x => scopeSubs.Contains(x.SubDistrictId)).ToListAsync(ct);
        await RejectCodesOwnedElsewhereAsync(db.Set<RevenueVillage>(), existing, s.Villages.Select(x => x.Code), "village", ct);
        var parentCode = Reverse(subIds);
        var result = run.Apply(
            "village", existing, s.Villages, x => x.Code,
            _ => new RevenueVillage(),
            (e, x, d) =>
            {
                Common(e, x.Version, x.NameEn, x.NameLocal, d);
                Set(d, "subdistrict", parentCode.GetValueOrDefault(e.SubDistrictId), x.SubDistrictCode, _ => e.SubDistrictId = subIds[x.SubDistrictCode]);
                Set(d, "lgd_status", e.LgdStatus, x.Status, v => e.LgdStatus = v!);
                Set(d, "census_2001_code", e.Census2001Code, x.Census2001, v => e.Census2001Code = v);
                Set(d, "census_2011_code", e.Census2011Code, x.Census2011, v => e.Census2011Code = v);
            });
        counts["village"] = result.Counts;
        await SaveAsync(db, ct);
        return result.ByCode.ToDictionary(p => p.Key, p => p.Value.Id, StringComparer.Ordinal);
    }

    private static async Task<Dictionary<string, Guid>> ReconcileLocalBodiesAsync(
        DbContext db, Reconciler run, LgdSnapshot s, Guid stateId, Dictionary<string, ChangeCounts> counts, CancellationToken ct)
    {
        var existing = await db.Set<LocalBody>().Where(x => x.StateId == stateId).ToListAsync(ct);
        await RejectCodesOwnedElsewhereAsync(db.Set<LocalBody>(), existing, s.LocalBodies.Select(x => x.Code), "local_body", ct);

        // Assign every incoming body an ID first, so parents resolve regardless of order.
        var ids = existing.ToDictionary(e => e.LgdCode, e => e.Id, StringComparer.Ordinal);
        var created = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var b in s.LocalBodies.Where(b => !ids.ContainsKey(b.Code)))
        {
            created[b.Code] = run.NewId();
        }

        Guid IdOf(string code) => ids.TryGetValue(code, out var id) ? id : created[code];
        var codeOf = existing.ToDictionary(e => e.Id, e => e.LgdCode);

        var result = run.Apply(
            "local_body", existing, s.LocalBodies, x => x.Code,
            x => new LocalBody { Id = created[x.Code], StateId = stateId },
            (e, x, d) =>
            {
                Common(e, x.Version, x.NameEn, x.NameLocal, d);
                Set(d, "body_type_code", e.BodyTypeCode, x.TypeCode, v => e.BodyTypeCode = v!);
                Set(d, "body_type_name", e.BodyTypeName, x.TypeName, v => e.BodyTypeName = v!);
                var currentParent = e.ParentLocalBodyId is { } p ? codeOf.GetValueOrDefault(p) : null;
                Set(d, "parent_local_body", currentParent, x.ParentCode, _ => e.ParentLocalBodyId = x.ParentCode is null ? null : IdOf(x.ParentCode));
            });
        counts["local_body"] = result.Counts;

        // Insert in tier order (parents before children) so the self-referencing FK always resolves. An existing
        // body re-parented under a brand-new body keeps its old parent until that parent has been inserted.
        db.ChangeTracker.DetectChanges();
        var pending = db.ChangeTracker.Entries<LocalBody>().Where(x => x.State == EntityState.Added).Select(x => x.Entity).ToList();
        foreach (var entry in pending)
        {
            db.Entry(entry).State = EntityState.Detached;
        }

        var deferredParents = new Dictionary<LocalBody, Guid?>();
        foreach (var e in existing.Where(e => e.ParentLocalBodyId is { } p && created.ContainsValue(p)))
        {
            deferredParents[e] = e.ParentLocalBodyId;
            e.ParentLocalBodyId = db.Entry(e).Property(x => x.ParentLocalBodyId).OriginalValue;
        }

        await SaveAsync(db, ct);
        var remaining = pending.ToDictionary(p => p.Id);
        var inserted = new HashSet<Guid>(existing.Select(e => e.Id));
        while (remaining.Count > 0)
        {
            var ready = remaining.Values.Where(b => b.ParentLocalBodyId is null || inserted.Contains(b.ParentLocalBodyId.Value)).ToList();
            if (ready.Count == 0)
            {
                throw new PromotionRejectedException("local_body_parent_cycle", "Local body parents form a cycle or point outside the scope.");
            }

            foreach (var b in ready)
            {
                db.Add(b);
                inserted.Add(b.Id);
                remaining.Remove(b.Id);
            }

            await SaveAsync(db, ct);
        }

        foreach (var (e, parent) in deferredParents)
        {
            e.ParentLocalBodyId = parent;
        }

        await SaveAsync(db, ct);
        return result.ByCode.ToDictionary(p => p.Key, p => p.Value.Id, StringComparer.Ordinal);
    }

    private static async Task<CoverageCounts> ReconcileCoverageAsync(
        DbContext db, Reconciler run, LgdSnapshot s, Dictionary<string, Guid> villageIds, Dictionary<string, Guid> bodyIds, CancellationToken ct)
    {
        var scopeVillages = villageIds.Values.ToList();
        var current = await db.Set<VillageLocalBodyCoverage>()
            .Where(c => scopeVillages.Contains(c.VillageId) && c.EndedInRevisionId == null)
            .ToListAsync(ct);
        var currentByPair = current.ToDictionary(c => (c.VillageId, c.LocalBodyId));
        var incoming = s.Coverage.Select(c => (villageIds[c.VillageCode], bodyIds[c.LocalBodyCode])).ToHashSet();
        var villageCode = Reverse(villageIds);
        var bodyCode = Reverse(bodyIds);

        int added = 0, ended = 0, unchanged = 0;
        foreach (var pair in incoming)
        {
            if (currentByPair.ContainsKey(pair))
            {
                unchanged++;
                continue;
            }

            db.Add(new VillageLocalBodyCoverage { Id = run.NewId(), VillageId = pair.Item1, LocalBodyId = pair.Item2, FirstSeenRevisionId = run.RevisionId });
            added++;
        }

        foreach (var edge in current.Where(c => !incoming.Contains((c.VillageId, c.LocalBodyId))))
        {
            edge.EndedInRevisionId = run.RevisionId;
            run.Record("coverage", edge.Id, $"{villageCode.GetValueOrDefault(edge.VillageId)}>{bodyCode.GetValueOrDefault(edge.LocalBodyId)}", "edge_ended", []);
            ended++;
        }

        await SaveAsync(db, ct);
        return new CoverageCounts(added, ended, unchanged);
    }

    private static async Task RejectCodesOwnedElsewhereAsync<T>(DbSet<T> set, List<T> inScope, IEnumerable<string> incoming, string kind, CancellationToken ct)
        where T : ReferenceEntity
    {
        var known = inScope.Select(e => e.LgdCode).ToHashSet(StringComparer.Ordinal);
        var newCodes = incoming.Where(c => !known.Contains(c)).ToList();
        if (newCodes.Count == 0)
        {
            return;
        }

        var clash = await set.Where(e => newCodes.Contains(e.LgdCode)).Select(e => e.LgdCode).FirstOrDefaultAsync(ct);
        if (clash is not null)
        {
            throw new PromotionRejectedException(
                "code_in_other_scope",
                $"{kind} code {clash} already exists under a different parent scope. A cross-state move needs a reviewed lineage decision.");
        }
    }

    private static void Common(ReferenceEntity e, int version, string nameEn, string? nameLocal, Dictionary<string, object?> d)
    {
        Set(d, "lgd_version", e.LgdVersion == 0 ? null : e.LgdVersion.ToString(System.Globalization.CultureInfo.InvariantCulture),
            version.ToString(System.Globalization.CultureInfo.InvariantCulture), _ => e.LgdVersion = version);
        Set(d, "name_en", e.NameEn.Length == 0 ? null : e.NameEn, nameEn, v => e.NameEn = v!);
        Set(d, "name_local", e.NameLocal, nameLocal, v =>
        {
            e.NameLocal = v;
            e.NameLocalScript = ScriptDetector.Detect(v);
        });
    }

    private static void Set(Dictionary<string, object?> changes, string field, string? before, string? after, Action<string?> apply)
    {
        if (string.Equals(before, after, StringComparison.Ordinal))
        {
            return;
        }

        apply(after);
        changes[field] = new { from = before, to = after };
    }

    private static Dictionary<Guid, string> Reverse(Dictionary<string, Guid> map) => map.ToDictionary(p => p.Value, p => p.Key);

    /// <summary>Per-revision helper that matches by code and records changes.</summary>
    private sealed class Reconciler(DbContext db, Guid revisionId, DateTimeOffset now)
    {
        public Guid RevisionId { get; } = revisionId;

        public Guid NewId() => Guid.CreateVersion7(now);

        public (ChangeCounts Counts, Dictionary<string, TEntity> ByCode) Apply<TEntity, TIncoming>(
            string kind,
            List<TEntity> existing,
            IEnumerable<TIncoming> incoming,
            Func<TIncoming, string> code,
            Func<TIncoming, TEntity> create,
            Action<TEntity, TIncoming, Dictionary<string, object?>> apply)
            where TEntity : ReferenceEntity
        {
            var byCode = existing.ToDictionary(e => e.LgdCode, StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int added = 0, updated = 0, absent = 0, returned = 0, unchanged = 0;

            foreach (var item in incoming)
            {
                var c = code(item);
                seen.Add(c);
                if (!byCode.TryGetValue(c, out var entity))
                {
                    entity = create(item);
                    if (entity.Id == Guid.Empty)
                    {
                        entity.Id = NewId();
                    }

                    entity.LgdCode = c;
                    entity.FirstSeenRevisionId = RevisionId;
                    apply(entity, item, []);
                    db.Add(entity);
                    byCode[c] = entity;
                    added++;
                    continue;
                }

                var changes = new Dictionary<string, object?>(StringComparer.Ordinal);
                apply(entity, item, changes);
                if (!entity.PresentInSource)
                {
                    entity.PresentInSource = true;
                    Record(kind, entity.Id, c, "returned", changes);
                    returned++;
                }
                else if (changes.Count > 0)
                {
                    Record(kind, entity.Id, c, "updated", changes);
                    updated++;
                }
                else
                {
                    unchanged++;
                }
            }

            foreach (var entity in existing.Where(e => e.PresentInSource && !seen.Contains(e.LgdCode)))
            {
                entity.PresentInSource = false;
                Record(kind, entity.Id, entity.LgdCode, "absent", []);
                absent++;
            }

            return (new ChangeCounts(added, updated, absent, returned, unchanged), byCode);
        }

        public void Record(string kind, Guid entityId, string code, string change, Dictionary<string, object?> details) =>
            db.Add(new EntityChange
            {
                Id = NewId(),
                RevisionId = RevisionId,
                EntityKind = kind,
                EntityId = entityId,
                LgdCode = code,
                ChangeKind = change,
                DetailsJson = JsonSerializer.Serialize(details),
            });
    }
}
