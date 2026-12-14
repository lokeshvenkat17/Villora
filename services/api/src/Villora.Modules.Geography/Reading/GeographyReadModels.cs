namespace Villora.Modules.Geography.Reading;

// Public read models for the geography reference. They are API response shapes, never EF entities.
// Every name-bearing item carries the official LGD English name, the name chosen for the requested
// language, that name's language, and whether the requested language was unavailable (fallback).

/// <summary>A parent place shown alongside a result so that repeated names can be told apart.</summary>
public sealed record PlaceRef(
    Guid Id,
    string OfficialCode,
    string OfficialName,
    string DisplayName,
    string NameLanguage,
    bool UsedLanguageFallback);

/// <summary>
/// The imported reference revision that a result comes from. <see cref="Attribution"/> is the source acknowledgement
/// that clients must show wherever this data is displayed.
/// </summary>
public sealed record ReferenceSource(
    string Publisher,
    string Scope,
    Guid RevisionId,
    long RevisionSequence,
    DateTimeOffset ImportedAt,
    string Attribution);

public sealed record StateSummary(
    Guid Id,
    string OfficialCode,
    string Kind,
    string OfficialName,
    string DisplayName,
    string NameLanguage,
    bool UsedLanguageFallback,
    ReferenceSource? Reference);

public sealed record DistrictSummary(
    Guid Id,
    Guid StateId,
    string OfficialCode,
    string OfficialName,
    string DisplayName,
    string NameLanguage,
    bool UsedLanguageFallback);

/// <summary>
/// A sub-district. <see cref="UnitType"/> is always "subdistrict"; <see cref="LocalTerm"/> is the term the state
/// uses for it (for example "mandal" in Andhra Pradesh) and is a localization key, not a separate identity.
/// </summary>
public sealed record SubdistrictSummary(
    Guid Id,
    Guid DistrictId,
    string OfficialCode,
    string UnitType,
    string LocalTerm,
    string OfficialName,
    string DisplayName,
    string NameLanguage,
    bool UsedLanguageFallback);

/// <summary>
/// A revenue village. <see cref="PreviewActive"/> says whether the village is an activated community that can be
/// joined. It is false for every village until village activation exists: importing a reference never activates one.
/// </summary>
public sealed record VillageSummary(
    Guid Id,
    Guid SubdistrictId,
    string OfficialCode,
    string OfficialName,
    string DisplayName,
    string NameLanguage,
    bool UsedLanguageFallback,
    string LgdStatus,
    bool PreviewActive,
    PlaceRef District,
    PlaceRef Subdistrict);

/// <summary>
/// A gram panchayat with a current LGD coverage edge to the village. A village may have none, one or several.
/// <see cref="Extent"/> is "unknown" because LGD's mapping does not say whether coverage is whole or partial.
/// </summary>
public sealed record GramPanchayatCoverage(
    Guid LocalBodyId,
    string OfficialCode,
    string BodyType,
    string OfficialName,
    string DisplayName,
    string NameLanguage,
    bool UsedLanguageFallback,
    string Extent);

public sealed record VillageDetail(
    Guid Id,
    string OfficialCode,
    string OfficialName,
    string DisplayName,
    string NameLanguage,
    bool UsedLanguageFallback,
    string LgdStatus,
    bool PreviewActive,
    PlaceRef State,
    PlaceRef District,
    PlaceRef Subdistrict,
    string SubdistrictLocalTerm,
    IReadOnlyList<GramPanchayatCoverage> GovernanceCoverage,
    ReferenceSource? Source);

/// <summary>Position after the last returned item, in the (official name, ID) sort order.</summary>
public sealed record Keyset(string Name, Guid Id);

/// <summary>One page of results. <see cref="Last"/> is set only when more results follow.</summary>
public sealed record Slice<T>(IReadOnlyList<T> Items, bool HasMore, Keyset? Last);
