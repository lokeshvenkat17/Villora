using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villora.Modules.Identity.Domain;

namespace Villora.Modules.Identity.Infrastructure;

internal static class IdentitySchema
{
    public const string Name = "identity";
    public const int NameLength = 120;
    public const int IssuerLength = 128;
    public const int SubjectLength = 128;
    public const int HashLength = 32;
}

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users", IdentitySchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(IdentitySchema.NameLength).IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.StatusChangedAt).HasColumnName("status_changed_at");
        b.ToTable(t => t.HasCheckConstraint("ck_users_status", "status IN ('active', 'disabled')"));
    }
}

internal sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> b)
    {
        b.ToTable("enrollments", IdentitySchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.Issuer).HasColumnName("issuer").HasMaxLength(IdentitySchema.IssuerLength).IsRequired();
        b.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(IdentitySchema.SubjectLength).IsRequired();
        b.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(IdentitySchema.NameLength).IsRequired();
        b.Property(x => x.EnrolledBy).HasColumnName("enrolled_by").HasMaxLength(128).IsRequired();
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.RevokedAt).HasColumnName("revoked_at");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        // At most one live enrollment per provider identity.
        b.HasIndex(x => new { x.Issuer, x.Subject }).IsUnique().HasFilter("revoked_at IS NULL");
    }
}

internal sealed class ExternalIdentityConfiguration : IEntityTypeConfiguration<ExternalIdentity>
{
    public void Configure(EntityTypeBuilder<ExternalIdentity> b)
    {
        b.ToTable("external_identities", IdentitySchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Issuer).HasColumnName("issuer").HasMaxLength(IdentitySchema.IssuerLength).IsRequired();
        b.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(IdentitySchema.SubjectLength).IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        // Concurrent first sign-ins race on this index, so exactly one user is created.
        b.HasIndex(x => new { x.Issuer, x.Subject }).IsUnique();
    }
}

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> b)
    {
        b.ToTable("sessions", IdentitySchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Channel).HasColumnName("channel").HasMaxLength(16).IsRequired();
        b.Property(x => x.AuthenticatedAt).HasColumnName("authenticated_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.LastRotatedAt).HasColumnName("last_rotated_at");
        b.Property(x => x.IdleExpiresAt).HasColumnName("idle_expires_at");
        b.Property(x => x.AbsoluteExpiresAt).HasColumnName("absolute_expires_at");
        b.Property(x => x.AccessHash).HasColumnName("access_hash").HasMaxLength(IdentitySchema.HashLength).IsRequired();
        b.Property(x => x.AccessExpiresAt).HasColumnName("access_expires_at");
        b.Property(x => x.RefreshHash).HasColumnName("refresh_hash").HasMaxLength(IdentitySchema.HashLength).IsRequired();
        b.Property(x => x.RevokedAt).HasColumnName("revoked_at");
        b.Property(x => x.RevokedReason).HasColumnName("revoked_reason").HasMaxLength(64);
        b.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.AccessHash).IsUnique();
        b.HasIndex(x => x.RefreshHash).IsUnique();
        b.HasIndex(x => x.UserId);
        b.ToTable(t => t.HasCheckConstraint("ck_sessions_channel", "channel IN ('native', 'web')"));
    }
}

internal sealed class SpentRefreshKeyConfiguration : IEntityTypeConfiguration<SpentRefreshKey>
{
    public void Configure(EntityTypeBuilder<SpentRefreshKey> b)
    {
        b.ToTable("spent_refresh_keys", IdentitySchema.Name);
        b.HasKey(x => x.Hash);
        b.Property(x => x.Hash).HasColumnName("hash").HasMaxLength(IdentitySchema.HashLength);
        b.Property(x => x.SessionId).HasColumnName("session_id");
        b.Property(x => x.SpentAt).HasColumnName("spent_at");
        b.HasOne<Session>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.SessionId);
    }
}
