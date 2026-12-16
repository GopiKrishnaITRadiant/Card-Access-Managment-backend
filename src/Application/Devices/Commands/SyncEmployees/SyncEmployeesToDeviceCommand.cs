namespace CardAccessManagement.Application.Devices.Commands.SyncEmployees;

public sealed record EmployeeCardInput(int EmployeeId, string CardNumber);

public sealed record SyncEmployeesToDeviceRequest(
    IReadOnlyCollection<EmployeeCardInput> Employees,
    short Privilege = 0);

public sealed record SyncEmployeesToDeviceCommand(
    int DeviceId,
    IReadOnlyCollection<EmployeeCardInput> Employees,
    short Privilege = 0);

public sealed record SyncEmployeesToDeviceResponse(
    int DeviceId,
    string DeviceName,
    int QueuedCount,
    IReadOnlyList<int> QueuedJobIds,
    IReadOnlyList<int> SkippedInactiveEmployeeIds);
