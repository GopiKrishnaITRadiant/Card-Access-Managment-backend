using CardAccessManagement.Application.Employee.Dtos;

namespace CardAccessManagement.Application.Employee.Queries.EmployeeList;

public sealed record EmployeeListResponse(
    IReadOnlyList<EmployeeDto> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);