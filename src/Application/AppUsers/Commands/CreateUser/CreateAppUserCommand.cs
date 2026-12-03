using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.AppUsers.Commands.CreateUser;

public sealed class CreateAppUserCommand
{
    public string Email { get; set; } = default!;
    public string EmployeeCode { get; set; } = default!;
    public int CompanyId { get; set; } = default!;
    public int DepartmentId { get; set; } = default!;
    public int? DesignationId { get; set; } = default!;
    public int? GradeId { get; set; } = default!;
    public int? LocationId { get; set; } = default!;
    public int? TeamId { get; set; } = default!;
    public int EmploymentTypeId { get; set; } = default!;
    public int CategoryId { get; set; } = default!;
    public int HolidayGroupId { get; set; } = default!;
    public int ShiftGroupId { get; set; } = default!;
    public int ShiftRosterId { get; set; } = default!;
    public Gender Gender { get; set; } = default!;
    public DateOnly DateOfJoining { get; set; } = default!;
    public DateOnly? DateOfConfirmation { get; set; } = default!;
    public string? PhotoBlobPath { get; set; } = default!;
    public string Status { get; set; } = default!;
    public bool IsActive { get; set; } = default!;
    public string Password { get; set; } = default!;
    public string DisplayName { get; set; } = default!;
    public AppUserRole Role { get; set; } = default!;
}

