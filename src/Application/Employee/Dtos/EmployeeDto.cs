namespace CardAccessManagement.Application.Employee.Dtos;

public sealed record EmployeeDto(
    int Id,
    string EmployeeCode,
    string EmployeeName,
    int CompanyId,
    int DepartmentId,
    int? TeamId,
    DateOnly DateOfJoining,
    string Status,
    bool IsActive);