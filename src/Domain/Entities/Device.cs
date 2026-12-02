namespace CardAccessManagement.Domain.Entities;

public class Device : BaseAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;

    public int? LocationId { get; set; }
    public Location? Location { get; set; }

    public string IpAddress { get; set; } = string.Empty;
    public int Port { get; set; } = 4370;
    public string Protocol { get; set; } = "SDK";

    // Name of the secret in Azure Key Vault, never the key itself
    public string? CommKeySecretName { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastLogSyncAt { get; set; }

    public ICollection<DeviceUser> DeviceUsers { get; set; } = new List<DeviceUser>();
    public ICollection<DeviceJob> DeviceJobs { get; set; } = new List<DeviceJob>();
    public ICollection<PunchLog> PunchLogs { get; set; } = new List<PunchLog>();
}
