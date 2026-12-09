using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Employee.Dtos;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Employee.Queries.EmployeeList;

public sealed class EmployeeQueryHandler(
    IApplicationDbContext context,
    IValidator<EmployeeQuery> validator)
    : IQueryHandler<EmployeeQuery, EmployeeListResponse>
{
    public async Task<EmployeeListResponse> Handle(
        EmployeeQuery query,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(query, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var employeesQuery = context.Employees.AsNoTracking();

        if (query.TeamId.HasValue)
        {
            employeesQuery = employeesQuery.Where(
                employee => employee.TeamId == query.TeamId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim().ToLowerInvariant();

            employeesQuery = employeesQuery.Where(employee =>
                employee.EmployeeName.ToLower().Contains(searchTerm) ||
                employee.EmployeeCode.ToLower().Contains(searchTerm));
        }

        var totalCount = await employeesQuery.CountAsync(cancellationToken);

        var employees = await employeesQuery
            .OrderByDescending(employee => employee.DateOfJoining)
            .ThenByDescending(employee => employee.Id)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(employee => new EmployeeDto(
                employee.Id,
                employee.EmployeeCode,
                employee.EmployeeName,
                employee.CompanyId,
                employee.DepartmentId,
                employee.TeamId,
                employee.DateOfJoining,
                employee.Status,
                employee.IsActive))
            .ToListAsync(cancellationToken);

        return new EmployeeListResponse(
            employees,
            totalCount,
            query.PageNumber,
            query.PageSize);
    }
}