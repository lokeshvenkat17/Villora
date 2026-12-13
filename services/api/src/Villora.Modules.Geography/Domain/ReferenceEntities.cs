namespace Villora.Modules.Geography.Domain;

/// <summary>
/// Fields shared by every imported LGD reference entity. The internal <see cref="Id"/> is the only key other
/// modules may reference; it never changes, even when the LGD name, parent or status does. The LGD code is the
/// external identifier and is unique only within its own entity type.
/// </summary>
public abstract class ReferenceEntity
{
    public Guid Id { get; set; }

    /// <summary>Official LGD code, stored as text so it is never reformatted.</summary>
    public string LgdCode { get; set; } = "";

    /// <summary>LGD's per-entity version number as published. Not a dataset revision.</summary>
    public int LgdVersion { get; set; }

    public string NameEn { get; set; } = "";

    /// <summary>The export's "In Local" name, exactly as published. Its language is not stated by the source.</summary>
    public string? NameLocal { get; set; }

    /// <summary>Scripts detected in <see cref="NameLocal"/> (for example "telugu" or "latin"). Evidence of glyphs, not of language.</summary>
    public string? NameLocalScript { get; set; }

    /// <summary>False once a later full snapshot omits the entity. Omission never deletes a row.</summary>
    public bool PresentInSource { get; set; } = true;

    /// <summary>Revision that first introduced the entity. Being present in the head revision is recorded by
    /// <see cref="PresentInSource"/>; there is deliberately no "last seen" column so a re-import does not rewrite
    /// every unchanged row.</summary>
    public Guid FirstSeenRevisionId { get; set; }
}

public sealed class GeoState : ReferenceEntity
{
    /// <summary>"S" for a state or "U" for a union territory, as published.</summary>
    public string StateOrUt { get; set; } = "";

    public string? Census2001Code { get; set; }

    public string? Census2011Code { get; set; }
}

public sealed class District : ReferenceEntity
{
    public Guid StateId { get; set; }

    public string? Census2001Code { get; set; }

    public string? Census2011Code { get; set; }
}

/// <summary>LGD sub-district. In Andhra Pradesh this is the mandal; the UI label is a presentation concern.</summary>
public sealed class SubDistrict : ReferenceEntity
{
    public Guid DistrictId { get; set; }

    public string? Census2001Code { get; set; }

    public string? Census2011Code { get; set; }
}

public sealed class RevenueVillage : ReferenceEntity
{
    public Guid SubDistrictId { get; set; }

    /// <summary>LGD village status as published, for example "Inhabitant", "Un-Inhabitant" or "Forest".</summary>
    public string LgdStatus { get; set; } = "";

    public string? Census2001Code { get; set; }

    public string? Census2011Code { get; set; }
}

/// <summary>
/// A PRI local body (Zilla Parishad, Mandal Panchayat or Gram Panchayat). Kept separate from the land hierarchy:
/// a local body code can equal a sub-district code while naming a different place.
/// </summary>
public sealed class LocalBody : ReferenceEntity
{
    public Guid StateId { get; set; }

    /// <summary>LGD local body type code as published ("1" Zilla Parishad, "2" Mandal Panchayat, "3" Grama Panchayat in AP).</summary>
    public string BodyTypeCode { get; set; } = "";

    public string BodyTypeName { get; set; } = "";

    /// <summary>Parent body in the PRI tier hierarchy. This is not territorial coverage.</summary>
    public Guid? ParentLocalBodyId { get; set; }

    public const string GramPanchayatTypeCode = "3";
}

/// <summary>
/// One published village → Gram Panchayat row. A village may have several; a GP may cover several villages.
/// The source states neither extent nor effective dates, so none are stored. An edge that disappears from a later
/// snapshot is ended, not deleted, so historical coverage stays queryable.
/// </summary>
public sealed class VillageLocalBodyCoverage
{
    public Guid Id { get; set; }

    public Guid VillageId { get; set; }

    public Guid LocalBodyId { get; set; }

    public Guid FirstSeenRevisionId { get; set; }

    public Guid? EndedInRevisionId { get; set; }
}
