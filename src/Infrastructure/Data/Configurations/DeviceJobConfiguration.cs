using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CardAccessManagement.Infrastructure.Data.Configurations;

public sealed class DeviceJobConfiguration : IEntityTypeConfiguration<DeviceJob>
{
    public void Configure(EntityTypeBuilder<DeviceJob> builder)
    {
        builder.ToTable("DeviceJobs");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.JobType)
            .IsRequired();

        builder.Property(x => x.Payload)
            .HasColumnType("jsonb");

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue(DeviceJobStatus.Pending);

        builder.Property(x => x.Attempts)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(4000);

        builder.Property(x => x.RequestedAt)
            .IsRequired();

        builder.Property(x => x.CompletedAt);

        builder.HasOne(x => x.Device)
            .WithMany(x => x.DeviceJobs)
            .HasForeignKey(x => x.DeviceId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RequestedByUser)
            .WithMany()
            .HasForeignKey(x => x.RequestedBy)
            .OnDelete(DeleteBehavior.SetNull);

        // Useful for finding pending jobs in queue order.
        builder.HasIndex(x => new { x.Status, x.RequestedAt })
            .HasDatabaseName("IX_DeviceJobs_Status_RequestedAt");

        builder.HasIndex(x => new { x.DeviceId, x.Status })
            .HasDatabaseName("IX_DeviceJobs_DeviceId_Status");

        builder.HasIndex(x => x.RequestedBy)
            .HasDatabaseName("IX_DeviceJobs_RequestedBy");
    }
}