using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Common.Interfaces;

public sealed record MicrosoftUserClaims(
    Guid ObjectId,
    string Email,
    string DisplayName,
    bool EmailVerified,
    string TenantId);

public sealed record MicrosoftProvisioningSettings(
    bool AutoProvisionUsers,
    AppUserRole DefaultRole);

public interface IMicrosoftTokenValidator
{
    MicrosoftProvisioningSettings ProvisioningSettings { get; }

    Task<MicrosoftUserClaims> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default);
}
