namespace Villora.Modules.Geography.Domain;

/// <summary>One promoted reference snapshot. Revisions are append-only; the head pointer moves between them.</summary>
public sealed class ImportRevision
{
    public Guid Id { get; set; }

    /// <summary>Import scope, for example "IN-28" for Andhra Pradesh.</summary>
    public string Scope { get; set; } = "";

    /// <summary>1, 2, 3... within the scope. Orders revisions independently of clock time.</summary>
    public long Sequence { get; set; }

    /// <summary>SHA-256 over the adapter version, scope and the ordered role → file checksums.</summary>
    public string Fingerprint { get; set; } = "";

    public string AdapterVersion { get; set; } = "";

    /// <summary>The head this revision replaced, or null for the first revision in the scope.</summary>
    public Guid? BaseRevisionId { get; set; }

    /// <summary>"initial", "update" or "reapply" (re-promoting content that an older revision already carried).</summary>
    public string Kind { get; set; } = "";

    /// <summary>Name the operator supplied. Not an authenticated identity: this is a local operator command.</summary>
    public string Operator { get; set; } = "";

    public string Reason { get; set; } = "";

    public string CorrelationId { get; set; } = "";

    public DateTimeOffset PromotedAt { get; set; }

    /// <summary>Counts and change totals as JSON. No row payloads.</summary>
    public string SummaryJson { get; set; } = "{}";
}

/// <summary>The exact source file bytes a revision was built from.</summary>
public sealed class ImportSourceFile
{
    public Guid Id { get; set; }

    public Guid RevisionId { get; set; }

    public string Role { get; set; } = "";

    public string FileName { get; set; } = "";

    public string Sha256 { get; set; } = "";

    public long Bytes { get; set; }

    public string ReportTitle { get; set; } = "";

    /// <summary>The report's generation text as displayed (footer or workbook creation time). Not a publisher revision.</summary>
    public string? GeneratedAsDisplayed { get; set; }
}

/// <summary>The current revision for a scope. One row per scope; promotion locks it.</summary>
public sealed class ReferenceHead
{
    public string Scope { get; set; } = "";

    public Guid RevisionId { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>
/// Append-only record of a change a revision made to an existing entity or edge. Additions are not repeated here:
/// an entity's <c>first_seen_revision_id</c> already records them.
/// </summary>
public sealed class EntityChange
{
    public Guid Id { get; set; }

    public Guid RevisionId { get; set; }

    /// <summary>"state", "district", "subdistrict", "village", "local_body" or "coverage".</summary>
    public string EntityKind { get; set; } = "";

    public Guid EntityId { get; set; }

    public string LgdCode { get; set; } = "";

    /// <summary>"updated", "absent", "returned" or "edge_ended".</summary>
    public string ChangeKind { get; set; } = "";

    /// <summary>Changed fields with before/after values as JSON.</summary>
    public string DetailsJson { get; set; } = "{}";
}
