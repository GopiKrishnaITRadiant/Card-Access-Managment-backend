namespace CardAccessManagement.Application.Common.Interfaces;

public sealed record DeviceConnectionInfo(
    int DeviceId,
    string SerialNumber,
    string IpAddress,
    int Port,
    int CommKey);

public sealed record DeviceUserSyncPayload(
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string DeviceUserId,
    string? CardNumber,
    short Privilege,
    bool Enabled);

public sealed record DevicePunchRecord(
    string DeviceUserId,
    DateTimeOffset PunchTime,
    short VerifyMode,
    short InOutState);

public interface IDeviceSdkClient
{
    Task<bool> TestConnectionAsync(
        DeviceConnectionInfo device,
        CancellationToken cancellationToken = default);

    Task UpsertUserAsync(
        DeviceConnectionInfo device,
        DeviceUserSyncPayload user,
        CancellationToken cancellationToken = default);

    Task DisableUserAsync(
        DeviceConnectionInfo device,
        string deviceUserId,
        CancellationToken cancellationToken = default);

    Task DeleteUserAsync(
        DeviceConnectionInfo device,
        string deviceUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DevicePunchRecord>> FetchPunchLogsAsync(
        DeviceConnectionInfo device,
        CancellationToken cancellationToken = default);
}
