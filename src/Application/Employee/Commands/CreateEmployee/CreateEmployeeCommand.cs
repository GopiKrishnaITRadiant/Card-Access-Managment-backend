using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Employees.Commands.CreateEmployee;

public sealed record CreateEmployeeCommand
{
    public string EmployeeCode { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;

    public int CompanyId { get; init; }
    public int DepartmentId { get; init; }
    public int? DesignationId { get; init; }
    public int? GradeId { get; init; }
    public int? LocationId { get; init; }
    public int? TeamId { get; init; }

    public int EmploymentTypeId { get; init; }
    public int CategoryId { get; init; }
    public int HolidayGroupId { get; init; }
    public int ShiftGroupId { get; init; }
    public int ShiftRosterId { get; init; }

    public Gender Gender { get; init; }
    public DateOnly DateOfJoining { get; init; }
    public DateOnly? DateOfConfirmation { get; init; }
    public string? PhotoBlobPath { get; init; }
}

public sealed record CreateEmployeeResponse(
    int Id,
    string EmployeeCode,
    string EmployeeName,
    int CompanyId,
    int DepartmentId,
    string Status,
    bool IsActive);
