using CardAccessManagement.Application.Auth.Common;
using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Enums;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Auth.Login;

public sealed class AppUserLoginCommandHandler(
    IApplicationDbContext context,
    IValidator<AppUserLoginCommand> validator,
    IPasswordHasher passwordHasher,
    IAuthSessionService sessionService,
    TimeProvider timeProvider)
    : ICommandHandler<AppUserLoginCommand, AuthResponse>
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task<AuthResponse> Handle(
        AppUserLoginCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var utcNow = timeProvider.GetUtcNow();

        var user = await context.AppUsers
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        if (!user.IsActive)
        {
            throw new ForbiddenAccessException("Account is inactive. Contact your administrator.");
        }

        if (!user.IsLocalUser || string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            throw new ForbiddenAccessException(
                "Password sign-in is not enabled for this account. Please sign in with Microsoft.");
        }

        if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > utcNow)
        {
            var remainingMinutes = Math.Ceiling((user.LockoutEnd.Value - utcNow).TotalMinutes);
            throw new ForbiddenAccessException(
                $"Account is locked due to multiple failed sign-in attempts. Try again in {remainingMinutes} minute(s).");
        }

        var verification = passwordHasher.VerifyPassword(user, user.PasswordHash, command.Password);
        if (verification == PasswordVerificationStatus.Failed)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
            {
                user.LockoutEnd = utcNow.Add(LockoutDuration);
                user.FailedLoginAttempts = 0;
            }

            await context.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        if (verification == PasswordVerificationStatus.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, command.Password);
        }

        return await sessionService.IssueSessionAsync(
            user,
            AuthProvider.Local,
            familyId: null,
            command.IpAddress,
            command.UserAgent,
            cancellationToken);
    }
}