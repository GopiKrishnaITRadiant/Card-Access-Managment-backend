using CardAccessManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CardAccessManagement.Infrastructure.Data.Seeding;

public sealed class DeviceSeed(
    ApplicationDbContext context,
    IConfiguration configuration,
    ILogger<DeviceSeed> logger) : IDataSeeder
{
    public int Order => 30;

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        const string serialNumber = "CRJP225360174";

        var alreadyExists = await context.Devices
            .AsNoTracking()
            .AnyAsync(d => d.SerialNumber == serialNumber, cancellationToken);

        if (alreadyExists)
        {
            logger.LogInformation("Default eSSL X2008 device ({SerialNumber}) already exists.", serialNumber);
            return;
        }

        var hyderabadLocationId = await context.Locations
            .AsNoTracking()
            .Where(l => l.Name == "Hyderabad")
            .Select(l => (int?)l.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var ipAddress = configuration["Devices:DefaultX2008:IpAddress"]?.Trim();
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            ipAddress = "192.168.2.201";
        }

        var protocol = configuration["Devices:DefaultX2008:Protocol"]?.Trim();
        if (string.IsNullOrWhiteSpace(protocol))
        {
            protocol = "ADMS";
        }

        var device = new Device
        {
            Name = "X2008",
            SerialNumber = serialNumber,
            Model = "X2008",
            LocationId = hyderabadLocationId,
            IpAddress = ipAddress,
            Port = 4370,
            Protocol = protocol.ToUpperInvariant(),
            CommKeySecretName = configuration["Devices:DefaultX2008:CommKeySecretName"],
            IsActive = true,
        };

        await context.Devices.AddAsync(device, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Seeded eSSL X2008 device ({SerialNumber}) at {Ip}:{Port} for Hyderabad.",
            device.SerialNumber,
            device.IpAddress,
            device.Port);
    }
}
