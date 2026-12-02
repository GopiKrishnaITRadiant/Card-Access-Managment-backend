using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CardAccessManagement.Infrastructure.Data.Configurations;

public sealed class DeviceUserConfiguration : IEntityTypeConfiguration<DeviceUser>
{
    public void Configure(EntityTypeBuilder<DeviceUser> builder)
    {
        builder.ToTable("DeviceUsers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.DeviceUserId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Privilege)
            .IsRequired();

        builder.Property(x => x.SyncStatus)
            .IsRequired()
            .HasDefaultValue(DeviceUserSyncStatus.Pending);

        builder.Property(x => x.LastSyncedAt);

        // A device must not have duplicate user IDs.
        builder.HasIndex(x => new { x.DeviceId, x.DeviceUserId })
            .IsUnique()
            .HasDatabaseName("UX_DeviceUsers_DeviceId_DeviceUserId");

        // Prevent mapping the same employee to a device more than once.
        builder.HasIndex(x => new { x.DeviceId, x.EmployeeId })
            .IsUnique()
            .HasDatabaseName("UX_DeviceUsers_DeviceId_EmployeeId");

        builder.HasOne(x => x.Device)
            .WithMany(x => x.DeviceUsers)
            .HasForeignKey(x => x.DeviceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Employee)
            .WithMany(x => x.DeviceUsers)
            .HasForeignKey(x => x.EmployeeId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}