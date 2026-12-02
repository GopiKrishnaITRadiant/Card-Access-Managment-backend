using CardAccessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CardAccessManagement.Infrastructure.Data.Configurations;

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("Devices");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.SerialNumber).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Model).IsRequired().HasMaxLength(100);
        builder.Property(x => x.IpAddress).IsRequired().HasMaxLength(45);
        builder.Property(x => x.Port).IsRequired().HasDefaultValue(4370);
        builder.Property(x => x.Protocol).IsRequired().HasMaxLength(50).HasDefaultValue("SDK");

        builder.Property(x => x.CommKeySecretName)
            .HasMaxLength(256);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.LastLogSyncAt);

        // A serial number should identify one device.
        builder.HasIndex(x => x.SerialNumber)
            .IsUnique()
            .HasDatabaseName("UX_Devices_SerialNumber");

        builder.HasIndex(x => x.LocationId)
            .HasDatabaseName("IX_Devices_LocationId");

        builder.HasOne(x => x.Location)
            .WithMany()
            .HasForeignKey(x => x.LocationId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}