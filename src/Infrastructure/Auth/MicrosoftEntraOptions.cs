using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Infrastructure.Auth;

public sealed class MicrosoftEntraOptions
{
    public const string SectionName = "MicrosoftEntra";

    public bool Enabled { get; set; }
    public string TenantId { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string[] AllowedTenants { get; set; } = [];
    public bool AutoProvisionUsers { get; set; }
    public AppUserRole DefaultProvisionedRole { get; set; } = AppUserRole.ITAdmin;
}
