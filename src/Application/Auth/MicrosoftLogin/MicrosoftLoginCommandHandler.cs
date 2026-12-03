using CardAccessManagement.Application.Auth.Common;
using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Auth.MicrosoftLogin;

public sealed class MicrosoftLoginCommandHandler(
    IApplicationDbContext context,
    IValidator<MicrosoftLoginCommand> validator,
    IMicrosoftTokenValidator microsoftTokenValidator,
    IAuthSessionService sessionService)
    : ICommandHandler<MicrosoftLoginCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(
        MicrosoftLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var claims = await microsoftTokenValidator.ValidateIdTokenAsync(command.IdToken, cancellationToken);

        var user = await context.AppUsers
            .FirstOrDefaultAsync(
                u => u.EntraObjectId == claims.ObjectId || u.Email.ToLower() == claims.Email,
                cancellationToken);

        if (user is null)
        {
            var settings = microsoftTokenValidator.ProvisioningSettings;
            if (!settings.AutoProvisionUsers)
            {
                throw new ForbiddenAccessException(
                    "Your Microsoft account is not provisioned for this application. Contact your administrator.");
            }

            user = new AppUser
            {
                EntraObjectId = claims.ObjectId,
                Email = claims.Email,
                DisplayName = claims.DisplayName,
                Role = settings.DefaultRole,
                IsActive = true,
                IsLocalUser = false,
                IsEntraUser = true,
                IsEmailVerified = claims.EmailVerified,
            };

            await context.AppUsers.AddAsync(user, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            if (!user.IsActive)
            {
                throw new ForbiddenAccessException("Account is inactive. Contact your administrator.");
            }

            if (user.EntraObjectId.HasValue && user.EntraObjectId.Value != claims.ObjectId)
            {
                throw new UnauthorizedAccessException("Microsoft account identity mismatch.");
            }

            if (user.EntraObjectId.HasValue && !user.IsEntraUser)
            {
                throw new ForbiddenAccessException("Microsoft sign-in is disabled for this account.");
            }

            // First-time Entra link for a pre-provisioned local account matching a verified Entra email.
            if (!user.EntraObjectId.HasValue)
            {
                user.EntraObjectId = claims.ObjectId;
                user.IsEntraUser = true;
                user.IsEmailVerified = user.IsEmailVerified || claims.EmailVerified;
            }
        }

        return await sessionService.IssueSessionAsync(
            user,
            AuthProvider.Microsoft,
            familyId: null,
            command.IpAddress,
            command.UserAgent,
            cancellationToken);
    }
}
