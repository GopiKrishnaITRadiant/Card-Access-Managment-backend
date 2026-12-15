using CardAccessManagement.Application.AppUsers.Dtos;
using CardAccessManagement.Application.Common.Interfaces;

namespace CardAccessManagement.Application.AppUsers.Queries;

public sealed class GetAppUserQueryHandler(IApplicationDbContext context)
    : IQueryHandler<GetAppUserQuery, IReadOnlyList<GetAppUserDto>>
{
    public async Task<IReadOnlyList<GetAppUserDto>> Handle(
        GetAppUserQuery query,
        CancellationToken cancellationToken = default)
    {
        var usersQuery = context.AppUsers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var searchTerm = query.Search.Trim().ToLowerInvariant();

            usersQuery = usersQuery.Where(user =>
                user.Email.ToLower().Contains(searchTerm) ||
                user.DisplayName.ToLower().Contains(searchTerm) ||
                (user.Employee != null &&
                    (user.Employee.EmployeeName.ToLower().Contains(searchTerm) ||
                     user.Employee.EmployeeCode.ToLower().Contains(searchTerm))) ||
                (user.Team != null && user.Team.Name.ToLower().Contains(searchTerm)));
        }

        return await usersQuery
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Email)
            .Select(user => new GetAppUserDto
            {
                Email = user.Email,
                DisplayName = user.DisplayName,
                Employee = user.Employee != null ? user.Employee.EmployeeName : null,
                Team = user.Team != null ? user.Team.Name : null,
                IsActive = user.IsActive,
                LastLoginedAt= user.LastLoginAt!= null ? user.LastLoginAt : null
            })
            .ToListAsync(cancellationToken);
    }
}