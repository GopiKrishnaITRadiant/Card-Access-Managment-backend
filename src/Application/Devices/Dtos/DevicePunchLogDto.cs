namespace CardAccessManagement.Application.Devices.Dtos;

public sealed record DevicePunchLogDto(
    int Id,
    int DeviceId,
    string DeviceUserId,
    int? EmployeeId,
    string? EmployeeCode,
    string? EmployeeName,
    DateTimeOffset PunchTime,
    short? VerifyMode,
    short? InOutState,
    DateTimeOffset ReceivedAt);
