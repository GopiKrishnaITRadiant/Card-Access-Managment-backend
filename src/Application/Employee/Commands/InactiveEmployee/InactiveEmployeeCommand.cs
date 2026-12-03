namespace CardAccessManagement.Application.Employees.Commands.InactiveEmployee;

public sealed record InactiveEmployeeCommand(
    int Id,
    DateOnly? DateOfResigning = null,
    string? Status = null);

public sealed record InactiveEmployeeResponse(
    int Id,
    string EmployeeCode,
    string EmployeeName,
    bool IsActive,
    string Status,
    DateOnly? DateOfResigning,
    int DeactivatedCardsCount,
    int QueuedDeviceDisableJobsCount);
