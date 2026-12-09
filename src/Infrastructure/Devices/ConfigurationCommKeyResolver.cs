using CardAccessManagement.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;

namespace CardAccessManagement.Infrastructure.Devices;

public sealed class ConfigurationCommKeyResolver(IConfiguration configuration) : IDeviceCommKeyResolver
{
    public int Resolve(string? secretName)
    {
        if (string.IsNullOrWhiteSpace(secretName))
        {
            return 0;
        }

        var value = configuration[secretName] ?? configuration[$"DeviceCommKeys:{secretName}"];
        return int.TryParse(value, out var commKey) ? commKey : 0;
    }
}
