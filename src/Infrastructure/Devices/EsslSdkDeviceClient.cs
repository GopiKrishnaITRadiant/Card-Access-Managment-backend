using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using CardAccessManagement.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CardAccessManagement.Infrastructure.Devices;

/// <summary>
/// Integrates with eSSL / ZKTeco devices (e.g. X2008) over TCP Port 4370 using the
/// Standalone SDK (<c>zkemkeeper.CZKEM</c> COM component on Windows), with an optional
/// mock mode (<see cref="DeviceSyncOptions.UseMockSdk"/>) for local development.
/// </summary>
public sealed class EsslSdkDeviceClient(
    IOptions<DeviceSyncOptions> options,
    ILogger<EsslSdkDeviceClient> logger) : IDeviceSdkClient
{
    private const int DeleteUserBackupNumber = 12;

    private readonly DeviceSyncOptions _options = options.Value;
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _deviceLocks = new();

    public Task<bool> TestConnectionAsync(
        DeviceConnectionInfo device,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWithDeviceLockAsync(device, (_, _) => true, cancellationToken);
    }

    public Task UpsertUserAsync(
        DeviceConnectionInfo device,
        DeviceUserSyncPayload user,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWithDeviceLockAsync(device, (czkem, machineNumber) =>
        {
            if (_options.UseMockSdk)
            {
                logger.LogInformation(
                    "[MockSDK] Upserted user {DeviceUserId} ({EmployeeName}, Card={CardNumber}) to device {SerialNumber} ({Ip}:{Port})",
                    user.DeviceUserId,
                    user.EmployeeName,
                    user.CardNumber ?? "None",
                    device.SerialNumber,
                    device.IpAddress,
                    device.Port);
                return true;
            }

            if (!string.IsNullOrWhiteSpace(user.CardNumber))
            {
                bool cardSet = czkem!.SetStrCardNumber(user.CardNumber.Trim());
                if (!cardSet)
                {
                    ThrowLastSdkError(czkem, $"Failed to assign card '{user.CardNumber}' for user '{user.DeviceUserId}'.");
                }
            }

            bool userSet = czkem!.SSR_SetUserInfo(
                machineNumber,
                user.DeviceUserId,
                TruncateName(user.EmployeeName),
                string.Empty,
                (int)user.Privilege,
                user.Enabled);

            if (!userSet)
            {
                ThrowLastSdkError(czkem, $"SSR_SetUserInfo failed for user '{user.DeviceUserId}'.");
            }

            czkem.RefreshData(machineNumber);
            return true;
        }, cancellationToken);
    }

    public Task DisableUserAsync(
        DeviceConnectionInfo device,
        string deviceUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWithDeviceLockAsync(device, (czkem, machineNumber) =>
        {
            if (_options.UseMockSdk)
            {
                logger.LogInformation(
                    "[MockSDK] Disabled user {DeviceUserId} on device {SerialNumber} ({Ip}:{Port})",
                    deviceUserId,
                    device.SerialNumber,
                    device.IpAddress,
                    device.Port);
                return true;
            }

            bool disabled = czkem!.SSR_EnableUser(machineNumber, deviceUserId, false);
            if (!disabled)
            {
                ThrowLastSdkError(czkem, $"SSR_EnableUser(false) failed for user '{deviceUserId}'.");
            }

            czkem.RefreshData(machineNumber);
            return true;
        }, cancellationToken);
    }

    public Task DeleteUserAsync(
        DeviceConnectionInfo device,
        string deviceUserId,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWithDeviceLockAsync(device, (czkem, machineNumber) =>
        {
            if (_options.UseMockSdk)
            {
                logger.LogInformation(
                    "[MockSDK] Deleted user {DeviceUserId} from device {SerialNumber} ({Ip}:{Port})",
                    deviceUserId,
                    device.SerialNumber,
                    device.IpAddress,
                    device.Port);
                return true;
            }

            bool deleted = czkem!.SSR_DeleteEnrollData(machineNumber, deviceUserId, DeleteUserBackupNumber);
            if (!deleted)
            {
                ThrowLastSdkError(czkem, $"SSR_DeleteEnrollData failed for user '{deviceUserId}'.");
            }

            czkem.RefreshData(machineNumber);
            return true;
        }, cancellationToken);
    }

    public Task<IReadOnlyList<DevicePunchRecord>> FetchPunchLogsAsync(
        DeviceConnectionInfo device,
        CancellationToken cancellationToken = default)
    {
        return ExecuteWithDeviceLockAsync<IReadOnlyList<DevicePunchRecord>>(device, (czkem, machineNumber) =>
        {
            if (_options.UseMockSdk)
            {
                logger.LogInformation(
                    "[MockSDK] Fetched 0 punch logs from device {SerialNumber} ({Ip}:{Port})",
                    device.SerialNumber,
                    device.IpAddress,
                    device.Port);
                return [];
            }

            var records = new List<DevicePunchRecord>();

            if (!czkem!.ReadGeneralLogData(machineNumber))
            {
                return records;
            }

            string enrollNumber = string.Empty;
            int verifyMode = 0;
            int inOutMode = 0;
            int year = 0, month = 0, day = 0, hour = 0, minute = 0, second = 0, workCode = 0;

            while (czkem.SSR_GetGeneralLogData(
                machineNumber,
                ref enrollNumber,
                ref verifyMode,
                ref inOutMode,
                ref year,
                ref month,
                ref day,
                ref hour,
                ref minute,
                ref second,
                ref workCode))
            {
                var localPunch = new DateTime(year, month, day, hour, minute, second, DateTimeKind.Local);
                records.Add(new DevicePunchRecord(
                    enrollNumber,
                    new DateTimeOffset(localPunch).ToUniversalTime(),
                    (short)verifyMode,
                    (short)inOutMode));
            }

            return records;
        }, cancellationToken);
    }

    private async Task<T> ExecuteWithDeviceLockAsync<T>(
        DeviceConnectionInfo device,
        Func<dynamic?, int, T> operation,
        CancellationToken cancellationToken)
    {
        var deviceLock = _deviceLocks.GetOrAdd(device.DeviceId, _ => new SemaphoreSlim(1, 1));
        await deviceLock.WaitAsync(cancellationToken);

        try
        {
            if (_options.UseMockSdk)
            {
                return operation(null, _options.MachineNumber);
            }

            if (!OperatingSystem.IsWindows())
            {
                throw new PlatformNotSupportedException(
                    "eSSL zkemkeeper.dll SDK requires a Windows host (or enable DeviceSync:UseMockSdk for local dev).");
            }

            var zkemType = Type.GetTypeFromProgID("zkemkeeper.CZKEM")
                ?? throw new InvalidOperationException(
                    "eSSL SDK COM component 'zkemkeeper.CZKEM' is not registered. Install and register zkemkeeper.dll (regsvr32 zkemkeeper.dll) matching the process architecture.");

            dynamic? czkem = Activator.CreateInstance(zkemType);
            if (czkem is null)
            {
                throw new InvalidOperationException("Failed to instantiate zkemkeeper.CZKEM COM object.");
            }

            try
            {
                if (device.CommKey != 0)
                {
                    czkem.SetCommPassword(device.CommKey);
                }

                bool connected = czkem.Connect_Net(device.IpAddress, device.Port);
                if (!connected)
                {
                    ThrowLastSdkError(czkem, $"Unable to connect to eSSL device '{device.SerialNumber}' at {device.IpAddress}:{device.Port}.");
                }

                return operation(czkem, _options.MachineNumber);
            }
            finally
            {
                try
                {
                    czkem.Disconnect();
                }
                catch
                {
                    // Ignore disconnect errors during cleanup.
                }

                if (Marshal.IsComObject(czkem))
                {
                    Marshal.FinalReleaseComObject(czkem);
                }
            }
        }
        finally
        {
            deviceLock.Release();
        }
    }

    private static string TruncateName(string name)
    {
        var trimmed = name.Trim();
        return trimmed.Length <= 24 ? trimmed : trimmed[..24];
    }

    private static void ThrowLastSdkError(dynamic czkem, string contextMessage)
    {
        int errorCode = 0;
        czkem.GetLastError(ref errorCode);
        throw new InvalidOperationException($"{contextMessage} (eSSL SDK error code: {errorCode}).");
    }
}
