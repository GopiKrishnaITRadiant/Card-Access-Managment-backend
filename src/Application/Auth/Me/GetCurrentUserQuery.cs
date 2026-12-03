using CardAccessManagement.Application.Auth.Common;
using CardAccessManagement.Application.Common.Interfaces;

namespace CardAccessManagement.Application.Auth.Me;

public sealed record GetCurrentUserQuery;

public sealed class GetCurrentUserQueryHandler(
    IApplicationDbContext context,
    IUser currentUser,
    IAuthSessionService sessionService)
    : IQueryHandler<GetCurrentUserQuery, AuthUserDto>
{
    public async Task<AuthUserDto> Handle(
        GetCurrentUserQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(currentUser.Id, out var userId))
        {
            throw new UnauthorizedAccessException();
        }

        var user = await context.AppUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, cancellationToken)
            ?? throw new UnauthorizedAccessException();

        return sessionService.MapUser(user);
    }
}
