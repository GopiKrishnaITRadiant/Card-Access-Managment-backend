using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CardAccessManagement.Domain.Entities;

namespace CardAccessManagement.Infrastructure.Data.Configurations;

public class AuditTrailConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(a => a.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(a => a.EntityId).HasMaxLength(50).IsRequired();
        builder.Property(a => a.OldValuesJson).HasColumnType("nvarchar(max)");
        builder.Property(a => a.NewValuesJson).HasColumnType("nvarchar(max)");
        builder.Property(a => a.ChangedColumnsJson).HasColumnType("nvarchar(max)");

        builder.HasOne(a => a.AppUser)
            .WithMany()
            .HasForeignKey(a => a.AppUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.EntityName, a.EntityId });
        builder.HasIndex(a => a.OccurredAt);
    }
}