namespace CardAccessManagement.Application.Devices.Commands.SyncEmployees;

public sealed record SyncEmployeesToDeviceCommand(
    int DeviceId,
    IReadOnlyCollection<int> EmployeeIds,
    short Privilege = 0);

public sealed record SyncEmployeesToDeviceResponse(
    int DeviceId,
    string DeviceName,
    int QueuedCount,
    IReadOnlyList<int> QueuedJobIds,
    IReadOnlyList<int> SkippedInactiveEmployeeIds);
