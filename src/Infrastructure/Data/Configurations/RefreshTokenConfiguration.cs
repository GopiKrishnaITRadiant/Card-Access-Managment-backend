using CardAccessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CardAccessManagement.Infrastructure.Data.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.FamilyId)
            .IsRequired();

        builder.Property(x => x.TokenHash)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(x => x.AuthProvider)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.ExpiresAt)
            .IsRequired();

        builder.Property(x => x.ReplacedByTokenHash)
            .HasMaxLength(128);

        builder.Property(x => x.RevokedReason)
            .HasMaxLength(200);

        builder.Property(x => x.CreatedByIp)
            .HasMaxLength(64);

        builder.Property(x => x.RevokedByIp)
            .HasMaxLength(64);

        builder.Property(x => x.UserAgent)
            .HasMaxLength(512);

        builder.HasIndex(x => x.TokenHash)
            .IsUnique()
            .HasDatabaseName("UX_RefreshTokens_TokenHash");

        builder.HasIndex(x => new { x.AppUserId, x.FamilyId })
            .HasDatabaseName("IX_RefreshTokens_AppUserId_FamilyId");

        builder.HasIndex(x => new { x.AppUserId, x.RevokedAt, x.ExpiresAt })
            .HasDatabaseName("IX_RefreshTokens_AppUserId_RevokedAt_ExpiresAt");

        builder.HasOne(x => x.AppUser)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(x => x.AppUserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
