using System.ComponentModel.DataAnnotations;

namespace CardAccessManagement.Infrastructure.Devices;

public sealed class DeviceSyncOptions
{
    public const string SectionName = "DeviceSync";

    public bool Enabled { get; set; } = true;

    [Range(1, 3600)]
    public int PollIntervalSeconds { get; set; } = 5;

    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 3;

    [Range(1, 254)]
    public int MachineNumber { get; set; } = 1;

    /// <summary>
    /// Set to true for local development/testing without physical eSSL hardware or zkemkeeper.dll.
    /// </summary>
    public bool UseMockSdk { get; set; }
}
