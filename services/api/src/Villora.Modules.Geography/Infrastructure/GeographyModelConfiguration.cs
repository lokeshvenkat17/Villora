using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villora.Modules.Geography.Domain;

namespace Villora.Modules.Geography.Infrastructure;

/// <summary>
/// EF Core mappings for the Geography module. Everything lives in the <c>geo</c> schema and uses plain PostgreSQL
/// types (uuid, text, integer, boolean, timestamptz): no extensions, so the schema runs unchanged on local
/// PostgreSQL or any managed PostgreSQL service.
/// </summary>
internal static class GeoSchema
{
    public const string Name = "geo";
    public const int CodeLength = 16;
    public const int NameLength = 256;

    public static void MapReference<T>(EntityTypeBuilder<T> b, string table)
        where T : ReferenceEntity
    {
        b.ToTable(table, Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.LgdCode).HasColumnName("lgd_code").HasMaxLength(CodeLength).IsRequired();
        b.Property(x => x.LgdVersion).HasColumnName("lgd_version");
        b.Property(x => x.NameEn).HasColumnName("name_en").HasMaxLength(NameLength).IsRequired();
        b.Property(x => x.NameLocal).HasColumnName("name_local").HasMaxLength(NameLength);
        b.Property(x => x.NameLocalScript).HasColumnName("name_local_script").HasMaxLength(64);
        b.Property(x => x.PresentInSource).HasColumnName("present_in_source");
        b.Property(x => x.FirstSeenRevisionId).HasColumnName("first_seen_revision_id");
        b.HasIndex(x => x.LgdCode).IsUnique();
        b.HasOne<ImportRevision>().WithMany().HasForeignKey(x => x.FirstSeenRevisionId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class GeoStateConfiguration : IEntityTypeConfiguration<GeoState>
{
    public void Configure(EntityTypeBuilder<GeoState> b)
    {
        GeoSchema.MapReference(b, "states");
        b.Property(x => x.StateOrUt).HasColumnName("state_or_ut").HasMaxLength(1).IsRequired();
        b.Property(x => x.Census2001Code).HasColumnName("census_2001_code").HasMaxLength(GeoSchema.CodeLength);
        b.Property(x => x.Census2011Code).HasColumnName("census_2011_code").HasMaxLength(GeoSchema.CodeLength);
    }
}

internal sealed class DistrictConfiguration : IEntityTypeConfiguration<District>
{
    public void Configure(EntityTypeBuilder<District> b)
    {
        GeoSchema.MapReference(b, "districts");
        b.Property(x => x.StateId).HasColumnName("state_id");
        b.Property(x => x.Census2001Code).HasColumnName("census_2001_code").HasMaxLength(GeoSchema.CodeLength);
        b.Property(x => x.Census2011Code).HasColumnName("census_2011_code").HasMaxLength(GeoSchema.CodeLength);
        b.HasOne<GeoState>().WithMany().HasForeignKey(x => x.StateId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SubDistrictConfiguration : IEntityTypeConfiguration<SubDistrict>
{
    public void Configure(EntityTypeBuilder<SubDistrict> b)
    {
        GeoSchema.MapReference(b, "subdistricts");
        b.Property(x => x.DistrictId).HasColumnName("district_id");
        b.Property(x => x.Census2001Code).HasColumnName("census_2001_code").HasMaxLength(GeoSchema.CodeLength);
        b.Property(x => x.Census2011Code).HasColumnName("census_2011_code").HasMaxLength(GeoSchema.CodeLength);
        b.HasOne<District>().WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.DistrictId, x.NameEn });
    }
}

internal sealed class RevenueVillageConfiguration : IEntityTypeConfiguration<RevenueVillage>
{
    public void Configure(EntityTypeBuilder<RevenueVillage> b)
    {
        GeoSchema.MapReference(b, "revenue_villages");
        b.Property(x => x.SubDistrictId).HasColumnName("subdistrict_id");
        b.Property(x => x.LgdStatus).HasColumnName("lgd_status").HasMaxLength(64).IsRequired();
        b.Property(x => x.Census2001Code).HasColumnName("census_2001_code").HasMaxLength(GeoSchema.CodeLength);
        b.Property(x => x.Census2011Code).HasColumnName("census_2011_code").HasMaxLength(GeoSchema.CodeLength);
        b.HasOne<SubDistrict>().WithMany().HasForeignKey(x => x.SubDistrictId).OnDelete(DeleteBehavior.Restrict);
        // Browse villages of one mandal by name.
        b.HasIndex(x => new { x.SubDistrictId, x.NameEn });
    }
}

internal sealed class LocalBodyConfiguration : IEntityTypeConfiguration<LocalBody>
{
    public void Configure(EntityTypeBuilder<LocalBody> b)
    {
        GeoSchema.MapReference(b, "local_bodies");
        b.Property(x => x.StateId).HasColumnName("state_id");
        b.Property(x => x.BodyTypeCode).HasColumnName("body_type_code").HasMaxLength(8).IsRequired();
        b.Property(x => x.BodyTypeName).HasColumnName("body_type_name").HasMaxLength(64).IsRequired();
        b.Property(x => x.ParentLocalBodyId).HasColumnName("parent_local_body_id");
        b.HasOne<GeoState>().WithMany().HasForeignKey(x => x.StateId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<LocalBody>().WithMany().HasForeignKey(x => x.ParentLocalBodyId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.BodyTypeCode, x.ParentLocalBodyId });
    }
}

internal sealed class VillageLocalBodyCoverageConfiguration : IEntityTypeConfiguration<VillageLocalBodyCoverage>
{
    public void Configure(EntityTypeBuilder<VillageLocalBodyCoverage> b)
    {
        b.ToTable("village_local_body_coverage", GeoSchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.VillageId).HasColumnName("village_id");
        b.Property(x => x.LocalBodyId).HasColumnName("local_body_id");
        b.Property(x => x.FirstSeenRevisionId).HasColumnName("first_seen_revision_id");
        b.Property(x => x.EndedInRevisionId).HasColumnName("ended_in_revision_id");
        b.HasOne<RevenueVillage>().WithMany().HasForeignKey(x => x.VillageId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<LocalBody>().WithMany().HasForeignKey(x => x.LocalBodyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ImportRevision>().WithMany().HasForeignKey(x => x.FirstSeenRevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ImportRevision>().WithMany().HasForeignKey(x => x.EndedInRevisionId).OnDelete(DeleteBehavior.Restrict);
        // At most one current edge per village/local body pair; ended edges stay as history.
        b.HasIndex(x => new { x.VillageId, x.LocalBodyId }).IsUnique().HasFilter("ended_in_revision_id IS NULL");
        b.HasIndex(x => x.LocalBodyId);
    }
}

internal sealed class ImportRevisionConfiguration : IEntityTypeConfiguration<ImportRevision>
{
    public void Configure(EntityTypeBuilder<ImportRevision> b)
    {
        b.ToTable("import_revisions", GeoSchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.Scope).HasColumnName("scope").HasMaxLength(32).IsRequired();
        b.Property(x => x.Sequence).HasColumnName("sequence");
        b.Property(x => x.Fingerprint).HasColumnName("fingerprint").HasMaxLength(64).IsRequired();
        b.Property(x => x.AdapterVersion).HasColumnName("adapter_version").HasMaxLength(64).IsRequired();
        b.Property(x => x.BaseRevisionId).HasColumnName("base_revision_id");
        b.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(16).IsRequired();
        b.Property(x => x.Operator).HasColumnName("operator").HasMaxLength(128).IsRequired();
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
        b.Property(x => x.CorrelationId).HasColumnName("correlation_id").HasMaxLength(64).IsRequired();
        b.Property(x => x.PromotedAt).HasColumnName("promoted_at");
        b.Property(x => x.SummaryJson).HasColumnName("summary_json").IsRequired();
        b.HasIndex(x => new { x.Scope, x.Sequence }).IsUnique();
        b.HasOne<ImportRevision>().WithMany().HasForeignKey(x => x.BaseRevisionId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ImportSourceFileConfiguration : IEntityTypeConfiguration<ImportSourceFile>
{
    public void Configure(EntityTypeBuilder<ImportSourceFile> b)
    {
        b.ToTable("import_source_files", GeoSchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.RevisionId).HasColumnName("revision_id");
        b.Property(x => x.Role).HasColumnName("role").HasMaxLength(32).IsRequired();
        b.Property(x => x.FileName).HasColumnName("file_name").HasMaxLength(GeoSchema.NameLength).IsRequired();
        b.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsRequired();
        b.Property(x => x.Bytes).HasColumnName("bytes");
        b.Property(x => x.ReportTitle).HasColumnName("report_title").HasMaxLength(GeoSchema.NameLength).IsRequired();
        b.Property(x => x.GeneratedAsDisplayed).HasColumnName("generated_as_displayed").HasMaxLength(64);
        b.HasOne<ImportRevision>().WithMany().HasForeignKey(x => x.RevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.RevisionId, x.Role }).IsUnique();
    }
}

internal sealed class ReferenceHeadConfiguration : IEntityTypeConfiguration<ReferenceHead>
{
    public void Configure(EntityTypeBuilder<ReferenceHead> b)
    {
        b.ToTable("reference_heads", GeoSchema.Name);
        b.HasKey(x => x.Scope);
        b.Property(x => x.Scope).HasColumnName("scope").HasMaxLength(32);
        b.Property(x => x.RevisionId).HasColumnName("revision_id");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.HasOne<ImportRevision>().WithMany().HasForeignKey(x => x.RevisionId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class EntityChangeConfiguration : IEntityTypeConfiguration<EntityChange>
{
    public void Configure(EntityTypeBuilder<EntityChange> b)
    {
        b.ToTable("entity_changes", GeoSchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.RevisionId).HasColumnName("revision_id");
        b.Property(x => x.EntityKind).HasColumnName("entity_kind").HasMaxLength(16).IsRequired();
        b.Property(x => x.EntityId).HasColumnName("entity_id");
        b.Property(x => x.LgdCode).HasColumnName("lgd_code").HasMaxLength(GeoSchema.CodeLength * 2 + 1).IsRequired();
        b.Property(x => x.ChangeKind).HasColumnName("change_kind").HasMaxLength(16).IsRequired();
        b.Property(x => x.DetailsJson).HasColumnName("details_json").IsRequired();
        b.HasOne<ImportRevision>().WithMany().HasForeignKey(x => x.RevisionId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.EntityKind, x.EntityId });
        b.HasIndex(x => x.RevisionId);
    }
}
