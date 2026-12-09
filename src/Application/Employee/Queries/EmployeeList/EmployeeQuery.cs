namespace CardAccessManagement.Application.Employee.Queries.EmployeeList;

public sealed record EmployeeQuery(
    int? TeamId = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 10);