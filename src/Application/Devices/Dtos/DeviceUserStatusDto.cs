namespace CardAccessManagement.Application.Devices.Dtos;

public sealed record DeviceUserStatusDto(
    int Id,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string DeviceUserId,
    short Privilege,
    string SyncStatus,
    DateTimeOffset? LastSyncedAt);