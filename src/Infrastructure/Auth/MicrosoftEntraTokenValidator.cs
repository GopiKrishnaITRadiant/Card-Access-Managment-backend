using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace CardAccessManagement.Infrastructure.Auth;

/// <summary>
/// Validates Microsoft Entra ID (OIDC) ID tokens against Microsoft's published JWKS metadata.
/// Remains dormant until <see cref="MicrosoftEntraOptions.Enabled"/> is set to <c>true</c>.
/// </summary>
public sealed class MicrosoftEntraTokenValidator : IMicrosoftTokenValidator
{
    private readonly MicrosoftEntraOptions _options;
    private readonly JwtSecurityTokenHandler _tokenHandler = new();
    private readonly Lazy<ConfigurationManager<OpenIdConnectConfiguration>> _configurationManager;

    public MicrosoftEntraTokenValidator(IOptions<MicrosoftEntraOptions> options)
    {
        _options = options.Value;
        _configurationManager = new Lazy<ConfigurationManager<OpenIdConnectConfiguration>>(CreateConfigurationManager);
    }

    public MicrosoftProvisioningSettings ProvisioningSettings =>
        new(_options.AutoProvisionUsers, _options.DefaultProvisionedRole);

    public async Task<MicrosoftUserClaims> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            throw new ForbiddenAccessException("Microsoft Entra sign-in is not enabled.");
        }

        if (string.IsNullOrWhiteSpace(_options.ClientId))
        {
            throw new InvalidOperationException("MicrosoftEntra:ClientId must be configured when MicrosoftEntra:Enabled is true.");
        }

        var oidcConfig = await _configurationManager.Value.GetConfigurationAsync(cancellationToken);

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            IssuerValidator = ValidateIssuer,
            ValidateAudience = true,
            ValidAudience = _options.ClientId,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = oidcConfig.SigningKeys,
            ClockSkew = TimeSpan.FromMinutes(2),
        };

        ClaimsPrincipal principal;
        try
        {
            principal = _tokenHandler.ValidateToken(idToken, validationParameters, out _);
        }
        catch (SecurityTokenException ex)
        {
            throw new UnauthorizedAccessException("Invalid or expired Microsoft ID token.", ex);
        }

        var oidValue = principal.FindFirstValue("oid")
            ?? principal.FindFirstValue("http://schemas.microsoft.com/identity/claims/objectidentifier");

        if (!Guid.TryParse(oidValue, out var objectId))
        {
            throw new UnauthorizedAccessException("Microsoft ID token does not contain a valid object identifier (oid).");
        }

        var tenantId = principal.FindFirstValue("tid")
            ?? principal.FindFirstValue("http://schemas.microsoft.com/identity/claims/tenantid")
            ?? string.Empty;

        if (_options.AllowedTenants.Length > 0 &&
            !_options.AllowedTenants.Contains(tenantId, StringComparer.OrdinalIgnoreCase))
        {
            throw new ForbiddenAccessException("Your Microsoft tenant is not authorized to access this application.");
        }

        var email = principal.FindFirstValue("preferred_username")
            ?? principal.FindFirstValue(ClaimTypes.Email)
            ?? principal.FindFirstValue("email")
            ?? principal.FindFirstValue(ClaimTypes.Upn);

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new UnauthorizedAccessException("Microsoft ID token does not contain an email claim.");
        }

        var displayName = principal.FindFirstValue("name")
            ?? principal.FindFirstValue(ClaimTypes.Name)
            ?? email;

        return new MicrosoftUserClaims(
            objectId,
            email.Trim().ToLowerInvariant(),
            displayName.Trim(),
            EmailVerified: true,
            tenantId);
    }

    private ConfigurationManager<OpenIdConnectConfiguration> CreateConfigurationManager()
    {
        var tenantSegment = string.IsNullOrWhiteSpace(_options.TenantId)
            ? "common"
            : _options.TenantId.Trim();

        var metadataAddress = $"https://login.microsoftonline.com/{tenantSegment}/v2.0/.well-known/openid-configuration";
        return new ConfigurationManager<OpenIdConnectConfiguration>(
            metadataAddress,
            new OpenIdConnectConfigurationRetriever());
    }

    private string ValidateIssuer(string issuer, SecurityToken securityToken, TokenValidationParameters validationParameters)
    {
        if (!string.IsNullOrWhiteSpace(_options.TenantId) &&
            !string.Equals(_options.TenantId, "common", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(_options.TenantId, "organizations", StringComparison.OrdinalIgnoreCase))
        {
            var expectedV2 = $"https://login.microsoftonline.com/{_options.TenantId}/v2.0";
            var expectedV1 = $"https://sts.windows.net/{_options.TenantId}/";

            if (string.Equals(issuer, expectedV2, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(issuer, expectedV1, StringComparison.OrdinalIgnoreCase))
            {
                return issuer;
            }

            throw new SecurityTokenInvalidIssuerException($"Untrusted Entra issuer '{issuer}'.");
        }

        if (issuer.StartsWith("https://login.microsoftonline.com/", StringComparison.OrdinalIgnoreCase) ||
            issuer.StartsWith("https://sts.windows.net/", StringComparison.OrdinalIgnoreCase))
        {
            return issuer;
        }

        throw new SecurityTokenInvalidIssuerException($"Untrusted Entra issuer '{issuer}'.");
    }
}
