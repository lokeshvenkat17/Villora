using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villora.Modules.Audit.Domain;

namespace Villora.Modules.Audit.Infrastructure;

internal sealed class SecurityEventConfiguration : IEntityTypeConfiguration<SecurityEvent>
{
    public void Configure(EntityTypeBuilder<SecurityEvent> b)
    {
        b.ToTable("security_events", "audit");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.OccurredAt).HasColumnName("occurred_at");
        b.Property(x => x.Action).HasColumnName("action").HasMaxLength(64).IsRequired();
        b.Property(x => x.ActorKind).HasColumnName("actor_kind").HasMaxLength(16).IsRequired();
        b.Property(x => x.ActorId).HasColumnName("actor_id").HasMaxLength(128);
        b.Property(x => x.TargetType).HasColumnName("target_type").HasMaxLength(32).IsRequired();
        b.Property(x => x.TargetId).HasColumnName("target_id").HasMaxLength(128);
        b.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
        b.Property(x => x.CorrelationId).HasColumnName("correlation_id").HasMaxLength(64).IsRequired();
        b.HasIndex(x => x.OccurredAt);
        b.HasIndex(x => new { x.TargetType, x.TargetId });
    }
}
