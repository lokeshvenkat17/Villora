using Microsoft.EntityFrameworkCore;
using Villora.Modules.Geography.Domain;

namespace Villora.Modules.Geography.Reading;

/// <summary>Search input after boundary validation. <see cref="Text"/> is already normalized.</summary>
public sealed record VillageSearch(string Text, Guid? StateId, Guid? DistrictId, Guid? SubdistrictId);

/// <summary>Either a page of matches, or the name of the filter that is unknown or contradicts another filter.</summary>
public sealed record VillageSearchResult(Slice<VillageSummary>? Slice, string? InvalidFilter);

/// <summary>
/// Read-only queries over the current geography reference. Entities omitted by a later import
/// (<c>present_in_source = false</c>) and ended coverage edges are never returned. Lists are ordered by official
/// English name, then ID, and paged with a keyset. Every query starts from what the <see cref="PublicationScope"/>
/// publishes; anything outside it behaves as if it did not exist. A missing or unpublished parent returns <c>null</c>
/// so the caller can answer 404.
/// </summary>
public static class GeographyReader
{
    public const string Publisher = "Local Government Directory (LGD)";

    // LGD's copyright policy allows free reproduction if it is accurate, not misleading, and the source is
    // prominently acknowledged when published. https://lgdirectory.gov.in/copyRightPolicy.do
    public const string Attribution =
        "Source: Local Government Directory (LGD), Ministry of Panchayati Raj, Government of India " +
        "(https://lgdirectory.gov.in). Selected areas, reformatted by Villora. Not endorsed by the Government of India.";
    public const string GramPanchayatBodyType = "gramPanchayat";
    public const string UnknownExtent = "unknown";
    public const string SubdistrictUnitType = "subdistrict";

    /// <summary>Upper bound on the coverage edges embedded in a village detail.</summary>
    public const int MaxEmbeddedCoverage = 50;

    public static string ScopeForState(string stateCode) => "IN-" + stateCode;

    /// <summary>
    /// A value that changes whenever any reference head moves. Cursors carry it so that paging never mixes two
    /// reference revisions.
    /// </summary>
    public static async Task<string> ReferenceVersionAsync(DbContext db, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var heads = await db.Set<ReferenceHead>().AsNoTracking()
            .OrderBy(h => h.Scope)
            .Select(h => new { h.Scope, h.RevisionId })
            .ToListAsync(cancellationToken);
        return string.Join(';', heads.Select(h => h.Scope + "=" + h.RevisionId.ToString("N")));
    }

    public static async Task<Slice<StateSummary>> ListStatesAsync(
        DbContext db, PublicationScope scope, string language, Keyset? after, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var rows = await Page(After(PublishedStates(db, scope), after), limit)
            .ToListAsync(cancellationToken);
        var sources = await SourcesAsync(db, cancellationToken);
        return ToSlice(rows, limit, s =>
        {
            var name = Name(s, language);
            return new StateSummary(
                s.Id, s.LgdCode, s.StateOrUt == "U" ? "unionTerritory" : "state",
                s.NameEn, name.Name, name.Language, name.UsedFallback,
                sources.GetValueOrDefault(ScopeForState(s.LgdCode)));
        });
    }

    public static async Task<Slice<DistrictSummary>?> ListDistrictsAsync(
        DbContext db, PublicationScope scope, Guid stateId, string language, Keyset? after, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (!await PublishedStates(db, scope).AnyAsync(s => s.Id == stateId, cancellationToken))
        {
            return null;
        }

        var rows = await Page(After(PublishedDistricts(db, scope).Where(d => d.StateId == stateId), after), limit)
            .ToListAsync(cancellationToken);
        return ToSlice(rows, limit, d =>
        {
            var name = Name(d, language);
            return new DistrictSummary(d.Id, d.StateId, d.LgdCode, d.NameEn, name.Name, name.Language, name.UsedFallback);
        });
    }

    public static async Task<Slice<SubdistrictSummary>?> ListSubdistrictsAsync(
        DbContext db, PublicationScope scope, Guid districtId, string language, Keyset? after, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var stateCode = await (
                from d in PublishedDistricts(db, scope)
                join s in db.Set<GeoState>().AsNoTracking() on d.StateId equals s.Id
                where d.Id == districtId
                select s.LgdCode)
            .SingleOrDefaultAsync(cancellationToken);
        if (stateCode is null)
        {
            return null;
        }

        var term = SubdistrictTerms.ForState(stateCode);
        var rows = await Page(After(PublishedSubdistricts(db, scope).Where(m => m.DistrictId == districtId), after), limit)
            .ToListAsync(cancellationToken);
        return ToSlice(rows, limit, m =>
        {
            var name = Name(m, language);
            return new SubdistrictSummary(
                m.Id, m.DistrictId, m.LgdCode, SubdistrictUnitType, term, m.NameEn, name.Name, name.Language, name.UsedFallback);
        });
    }

    public static async Task<Slice<VillageSummary>?> ListVillagesAsync(
        DbContext db, PublicationScope scope, Guid subdistrictId, string language, Keyset? after, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var parents = await (
                from m in PublishedSubdistricts(db, scope)
                join d in db.Set<District>().AsNoTracking() on m.DistrictId equals d.Id
                where m.Id == subdistrictId
                select new { Subdistrict = m, District = d })
            .SingleOrDefaultAsync(cancellationToken);
        if (parents is null)
        {
            return null;
        }

        var rows = await Page(After(
                db.Set<RevenueVillage>().AsNoTracking().Where(v => v.SubDistrictId == subdistrictId && v.PresentInSource), after), limit)
            .ToListAsync(cancellationToken);
        var district = Ref(parents.District, language);
        var subdistrict = Ref(parents.Subdistrict, language);
        return ToSlice(rows, limit, v => Summary(v, district, subdistrict, language));
    }

    public static async Task<VillageSearchResult> SearchVillagesAsync(
        DbContext db, PublicationScope scope, VillageSearch search, string language, Keyset? after, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(search);

        // Resolve filters from the most specific one up, so a contradiction names the filter that caused it.
        var districtId = search.DistrictId;
        if (search.SubdistrictId is { } subdistrictId)
        {
            var parentDistrict = await PublishedSubdistricts(db, scope)
                .Where(m => m.Id == subdistrictId)
                .Select(m => (Guid?)m.DistrictId)
                .SingleOrDefaultAsync(cancellationToken);
            if (parentDistrict is null || (districtId is not null && districtId != parentDistrict))
            {
                return new VillageSearchResult(null, "subdistrictId");
            }

            districtId = parentDistrict;
        }

        if (districtId is { } resolvedDistrict)
        {
            var parentState = await PublishedDistricts(db, scope)
                .Where(d => d.Id == resolvedDistrict)
                .Select(d => (Guid?)d.StateId)
                .SingleOrDefaultAsync(cancellationToken);
            if (parentState is null)
            {
                return new VillageSearchResult(null, "districtId");
            }

            if (search.StateId is not null && search.StateId != parentState)
            {
                return new VillageSearchResult(null, search.SubdistrictId is null ? "districtId" : "subdistrictId");
            }
        }
        else if (search.StateId is { } stateId
            && !await PublishedStates(db, scope).AnyAsync(s => s.Id == stateId, cancellationToken))
        {
            return new VillageSearchResult(null, "stateId");
        }

        var query =
            from v in db.Set<RevenueVillage>().AsNoTracking()
            join m in PublishedSubdistricts(db, scope) on v.SubDistrictId equals m.Id
            join d in db.Set<District>().AsNoTracking() on m.DistrictId equals d.Id
            where v.PresentInSource
            select new VillageRow { Village = v, Subdistrict = m, District = d };

        if (search.SubdistrictId is { } m1)
        {
            query = query.Where(r => r.Village.SubDistrictId == m1);
        }
        else if (districtId is { } d1)
        {
            query = query.Where(r => r.Subdistrict.DistrictId == d1);
        }
        else if (search.StateId is { } s1)
        {
            query = query.Where(r => r.District.StateId == s1);
        }

        // Case-insensitive "contains" on the English and local names. A digits-only query also matches the LGD
        // code exactly. A sequential scan of the ~18,000 AP villages is fast enough for the preview; add an index
        // only when measurements show the need.
        // These lambdas are translated to SQL, where the database collation applies; .NET culture and
        // StringComparison overloads have no effect there and the culture-explicit overloads cannot be translated.
#pragma warning disable CA1304, CA1309, CA1311
        var pattern = SearchText.ContainsPattern(search.Text);
        var escape = SearchText.EscapeCharacter.ToString();
        var zwnj = SearchText.ZeroWidthNonJoiner;
        var zwj = SearchText.ZeroWidthJoiner;
        if (search.Text.All(char.IsAsciiDigit))
        {
            var code = search.Text;
            query = query.Where(r =>
                r.Village.LgdCode == code
                || EF.Functions.Like(r.Village.NameEn.ToLower(), pattern, escape)
                || (r.Village.NameLocal != null && EF.Functions.Like(r.Village.NameLocal.Replace(zwnj, string.Empty).Replace(zwj, string.Empty).ToLower(), pattern, escape)));
        }
        else
        {
            query = query.Where(r =>
                EF.Functions.Like(r.Village.NameEn.ToLower(), pattern, escape)
                || (r.Village.NameLocal != null && EF.Functions.Like(r.Village.NameLocal.Replace(zwnj, string.Empty).Replace(zwj, string.Empty).ToLower(), pattern, escape)));
        }

        if (after is not null)
        {
            var afterName = after.Name;
            var afterId = after.Id;
            query = query.Where(r =>
                string.Compare(r.Village.NameEn, afterName) > 0
                || (r.Village.NameEn == afterName && r.Village.Id.CompareTo(afterId) > 0));
        }

#pragma warning restore CA1304, CA1309, CA1311
        var rows = await query
            .OrderBy(r => r.Village.NameEn).ThenBy(r => r.Village.Id)
            .Take(limit + 1)
            .ToListAsync(cancellationToken);
        var slice = ToSlice(
            rows, limit,
            r => Summary(r.Village, Ref(r.District, language), Ref(r.Subdistrict, language), language),
            r => new Keyset(r.Village.NameEn, r.Village.Id));
        return new VillageSearchResult(slice, null);
    }

    public static async Task<Slice<GramPanchayatCoverage>?> ListGramPanchayatsAsync(
        DbContext db, PublicationScope scope, Guid villageId, string language, Keyset? after, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (!await PublishedVillages(db, scope).AnyAsync(v => v.Id == villageId, cancellationToken))
        {
            return null;
        }

        var rows = await Page(After(CurrentGramPanchayats(db, villageId), after), limit).ToListAsync(cancellationToken);
        return ToSlice(rows, limit, b => Coverage(b, language));
    }

    public static async Task<VillageDetail?> GetVillageAsync(
        DbContext db, PublicationScope scope, Guid villageId, string language, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var row = await (
                from v in db.Set<RevenueVillage>().AsNoTracking()
                join m in PublishedSubdistricts(db, scope) on v.SubDistrictId equals m.Id
                join d in db.Set<District>().AsNoTracking() on m.DistrictId equals d.Id
                join s in db.Set<GeoState>().AsNoTracking() on d.StateId equals s.Id
                where v.Id == villageId && v.PresentInSource
                select new { Village = v, Subdistrict = m, District = d, State = s })
            .SingleOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var coverage = await CurrentGramPanchayats(db, villageId)
            .OrderBy(b => b.NameEn).ThenBy(b => b.Id)
            .Take(MaxEmbeddedCoverage)
            .ToListAsync(cancellationToken);
        var sources = await SourcesAsync(db, cancellationToken);
        var name = Name(row.Village, language);
        return new VillageDetail(
            row.Village.Id, row.Village.LgdCode, row.Village.NameEn, name.Name, name.Language, name.UsedFallback,
            row.Village.LgdStatus, PreviewActive: false,
            Ref(row.State, language), Ref(row.District, language), Ref(row.Subdistrict, language),
            SubdistrictTerms.ForState(row.State.LgdCode),
            coverage.Select(b => Coverage(b, language)).ToList(),
            sources.GetValueOrDefault(ScopeForState(row.State.LgdCode)));
    }

    private sealed class VillageRow
    {
        public required RevenueVillage Village { get; init; }
        public required SubDistrict Subdistrict { get; init; }
        public required District District { get; init; }
    }

    // The published reference, top to bottom. Sub-districts are the unit of publication; a district or state is
    // published only when it leads to a published sub-district.
    private static IQueryable<SubDistrict> PublishedSubdistricts(DbContext db, PublicationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        var query = db.Set<SubDistrict>().AsNoTracking().Where(m => m.PresentInSource);
        if (scope.IsEverything)
        {
            return query;
        }

        var codes = scope.Codes;
        return query.Where(m => codes.Contains(m.LgdCode));
    }

    private static IQueryable<District> PublishedDistricts(DbContext db, PublicationScope scope)
    {
        var query = db.Set<District>().AsNoTracking().Where(d => d.PresentInSource);
        if (scope.IsEverything)
        {
            return query;
        }

        var subdistricts = PublishedSubdistricts(db, scope);
        return query.Where(d => subdistricts.Any(m => m.DistrictId == d.Id));
    }

    private static IQueryable<GeoState> PublishedStates(DbContext db, PublicationScope scope)
    {
        var query = db.Set<GeoState>().AsNoTracking().Where(s => s.PresentInSource);
        if (scope.IsEverything)
        {
            return query;
        }

        var districts = PublishedDistricts(db, scope);
        return query.Where(s => districts.Any(d => d.StateId == s.Id));
    }

    private static IQueryable<RevenueVillage> PublishedVillages(DbContext db, PublicationScope scope)
    {
        var subdistricts = PublishedSubdistricts(db, scope);
        return db.Set<RevenueVillage>().AsNoTracking()
            .Where(v => v.PresentInSource && subdistricts.Any(m => m.Id == v.SubDistrictId));
    }

    private static IQueryable<LocalBody> CurrentGramPanchayats(DbContext db, Guid villageId) =>
        from c in db.Set<VillageLocalBodyCoverage>().AsNoTracking()
        join b in db.Set<LocalBody>().AsNoTracking() on c.LocalBodyId equals b.Id
        where c.VillageId == villageId
            && c.EndedInRevisionId == null
            && b.PresentInSource
            && b.BodyTypeCode == LocalBody.GramPanchayatTypeCode
        select b;

    private static IQueryable<T> After<T>(IQueryable<T> query, Keyset? after)
        where T : ReferenceEntity
    {
        if (after is null)
        {
            return query;
        }

        var name = after.Name;
        var id = after.Id;
        // Translated to SQL: the comparison uses the same database collation as ORDER BY, which keyset paging needs.
#pragma warning disable CA1309
        return query.Where(x => string.Compare(x.NameEn, name) > 0 || (x.NameEn == name && x.Id.CompareTo(id) > 0));
#pragma warning restore CA1309
    }

    // One extra row tells whether another page exists.
    private static IQueryable<T> Page<T>(IQueryable<T> query, int limit)
        where T : ReferenceEntity =>
        query.OrderBy(x => x.NameEn).ThenBy(x => x.Id).Take(limit + 1);

    private static Slice<TOut> ToSlice<TIn, TOut>(List<TIn> rows, int limit, Func<TIn, TOut> map)
        where TIn : ReferenceEntity =>
        ToSlice(rows, limit, map, x => new Keyset(x.NameEn, x.Id));

    private static Slice<TOut> ToSlice<TIn, TOut>(List<TIn> rows, int limit, Func<TIn, TOut> map, Func<TIn, Keyset> key)
    {
        var hasMore = rows.Count > limit;
        var page = hasMore ? rows.GetRange(0, limit) : rows;
        return new Slice<TOut>(page.Select(map).ToList(), hasMore, hasMore ? key(page[^1]) : null);
    }

    private static async Task<Dictionary<string, ReferenceSource>> SourcesAsync(DbContext db, CancellationToken cancellationToken)
    {
        var heads = await (
                from h in db.Set<ReferenceHead>().AsNoTracking()
                join r in db.Set<ImportRevision>().AsNoTracking() on h.RevisionId equals r.Id
                select new { h.Scope, r.Id, r.Sequence, r.PromotedAt })
            .ToListAsync(cancellationToken);
        return heads.ToDictionary(
            h => h.Scope,
            h => new ReferenceSource(Publisher, h.Scope, h.Id, h.Sequence, h.PromotedAt, Attribution),
            StringComparer.Ordinal);
    }

    private static DisplayName Name(ReferenceEntity e, string language) =>
        DisplayNames.Choose(e.NameEn, e.NameLocal, e.NameLocalScript, language);

    private static PlaceRef Ref(ReferenceEntity e, string language)
    {
        var name = Name(e, language);
        return new PlaceRef(e.Id, e.LgdCode, e.NameEn, name.Name, name.Language, name.UsedFallback);
    }

    private static VillageSummary Summary(RevenueVillage v, PlaceRef district, PlaceRef subdistrict, string language)
    {
        var name = Name(v, language);
        return new VillageSummary(
            v.Id, v.SubDistrictId, v.LgdCode, v.NameEn, name.Name, name.Language, name.UsedFallback,
            v.LgdStatus, PreviewActive: false, district, subdistrict);
    }

    private static GramPanchayatCoverage Coverage(LocalBody b, string language)
    {
        var name = Name(b, language);
        return new GramPanchayatCoverage(
            b.Id, b.LgdCode, GramPanchayatBodyType, b.NameEn, name.Name, name.Language, name.UsedFallback, UnknownExtent);
    }
}
