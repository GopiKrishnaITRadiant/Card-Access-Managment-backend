using System.Globalization;
using System.Text.Json;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Devices.Adms;

public interface IAdmsDeviceService
{
    Task<string?> GetHandshakeOptionsAsync(string serialNumber, CancellationToken cancellationToken);

    Task<string?> IngestDataAsync(string serialNumber, string? table, string body, CancellationToken cancellationToken);

    Task<string?> GetPendingCommandsAsync(string serialNumber, CancellationToken cancellationToken);

    Task<string?> ProcessCommandAckAsync(string serialNumber, string body, CancellationToken cancellationToken);
}

public sealed class AdmsDeviceService(
    IApplicationDbContext context,
    TimeProvider timeProvider) : IAdmsDeviceService
{
    private const int MaxAttempts = 3;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<string?> GetHandshakeOptionsAsync(string serialNumber, CancellationToken cancellationToken)
    {
        var device = await FindActiveDeviceAsync(serialNumber, cancellationToken);
        if (device is null)
        {
            return null;
        }

        return string.Join(
            "\r\n",
            $"GET OPTION FROM: {device.SerialNumber}",
            "Stamp=0",
            "OpStamp=0",
            "PhotoStamp=0",
            "ErrorDelay=30",
            "Delay=10",
            "TransTimes=00:00;14:00",
            "TransInterval=1",
            "TransFlag=TransData AttLog OpLog",
            "Realtime=1",
            "Encrypt=0");
    }

    public async Task<string?> IngestDataAsync(
        string serialNumber,
        string? table,
        string body,
        CancellationToken cancellationToken)
    {
        var device = await FindActiveDeviceAsync(serialNumber, cancellationToken);
        if (device is null)
        {
            return null;
        }

        if (string.Equals(table, "OPERLOG", StringComparison.OrdinalIgnoreCase))
        {
            var syncedUsers = await IngestOperationalUsersAsync(device.Id, body, cancellationToken);
            return $"OK: {syncedUsers}";
        }

        if (!string.Equals(table, "ATTLOG", StringComparison.OrdinalIgnoreCase))
        {
            return "OK";
        }

        var utcNow = timeProvider.GetUtcNow();
        var parsedPunches = ParseAttendanceLogs(body);
        if (parsedPunches.Count == 0)
        {
            return "OK: 0";
        }

        var userMap = await context.DeviceUsers
            .AsNoTracking()
            .Where(du => du.DeviceId == device.Id)
            .ToDictionaryAsync(du => du.DeviceUserId, du => du.EmployeeId, cancellationToken);

        var minTime = parsedPunches.Min(p => p.PunchTime);
        var maxTime = parsedPunches.Max(p => p.PunchTime);

        var existingKeys = await context.PunchLogs
            .AsNoTracking()
            .Where(p => p.DeviceId == device.Id && p.PunchTime >= minTime && p.PunchTime <= maxTime)
            .Select(p => new { p.DeviceUserId, p.PunchTime })
            .ToListAsync(cancellationToken);

        var knownPunches = existingKeys.Select(k => (k.DeviceUserId, k.PunchTime)).ToHashSet();
        var insertedCount = 0;

        foreach (var punch in parsedPunches)
        {
            if (!knownPunches.Add((punch.DeviceUserId, punch.PunchTime)))
            {
                continue;
            }

            userMap.TryGetValue(punch.DeviceUserId, out var employeeId);

            await context.PunchLogs.AddAsync(new PunchLog
            {
                DeviceId = device.Id,
                DeviceUserId = punch.DeviceUserId,
                EmployeeId = employeeId == 0 ? null : employeeId,
                PunchTime = punch.PunchTime,
                VerifyMode = punch.VerifyMode,
                InOutState = punch.InOutState,
                ReceivedAt = utcNow,
            }, cancellationToken);

            insertedCount++;
        }

        device.LastLogSyncAt = utcNow;
        await context.SaveChangesAsync(cancellationToken);

        return $"OK: {insertedCount}";
    }

    public async Task<string?> GetPendingCommandsAsync(string serialNumber, CancellationToken cancellationToken)
    {
        var device = await FindActiveDeviceAsync(serialNumber, cancellationToken);
        if (device is null)
        {
            return null;
        }

        var pendingJobs = await context.DeviceJobs
            .Where(j => j.DeviceId == device.Id
                     && j.Status == DeviceJobStatus.Pending
                     && j.Attempts < MaxAttempts)
            .OrderBy(j => j.RequestedAt)
            .Take(10)
            .ToListAsync(cancellationToken);

        if (pendingJobs.Count == 0)
        {
            return "OK";
        }

        var commands = new List<string>(pendingJobs.Count);

        foreach (var job in pendingJobs)
        {
            var admsCommand = FormatAdmsCommand(job);
            if (admsCommand is not null)
            {
                commands.Add(admsCommand);
                job.Status = DeviceJobStatus.Running;
            }
            else
            {
                job.Status = DeviceJobStatus.Failed;
                job.ErrorMessage = "Unsupported or invalid job payload for ADMS.";
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        return commands.Count == 0 ? "OK" : string.Join("\r\n", commands);
    }

    public async Task<string?> ProcessCommandAckAsync(
        string serialNumber,
        string body,
        CancellationToken cancellationToken)
    {
        var device = await FindActiveDeviceAsync(serialNumber, cancellationToken);
        if (device is null)
        {
            return null;
        }

        var acks = ParseCommandAcks(body);
        if (acks.Count == 0)
        {
            return "OK";
        }

        var jobIds = acks.Select(a => a.JobId).Distinct().ToList();
        var jobs = await context.DeviceJobs
            .Where(j => j.DeviceId == device.Id && jobIds.Contains(j.Id))
            .ToDictionaryAsync(j => j.Id, cancellationToken);

        var utcNow = timeProvider.GetUtcNow();

        foreach (var (jobId, returnCode) in acks)
        {
            if (!jobs.TryGetValue(jobId, out var job))
            {
                continue;
            }

            if (returnCode == 0)
            {
                job.Status = DeviceJobStatus.Completed;
                job.CompletedAt = utcNow;
                job.ErrorMessage = null;

                await UpdateDeviceUserFromJobAsync(device.Id, job, isSuccess: true, utcNow, cancellationToken);
            }
            else
            {
                job.Attempts += 1;
                job.ErrorMessage = $"ADMS device returned error code {returnCode}.";
                job.Status = job.Attempts >= MaxAttempts ? DeviceJobStatus.Failed : DeviceJobStatus.Pending;

                if (job.Status == DeviceJobStatus.Failed)
                {
                    await UpdateDeviceUserFromJobAsync(device.Id, job, isSuccess: false, utcNow, cancellationToken);
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return "OK";
    }

    private async Task<Device?> FindActiveDeviceAsync(string serialNumber, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(serialNumber))
        {
            return null;
        }

        var normalized = serialNumber.Trim().ToLowerInvariant();
        return await context.Devices
            .FirstOrDefaultAsync(
                d => d.SerialNumber.ToLower() == normalized && d.IsActive,
                cancellationToken);
    }

    private async Task UpdateDeviceUserFromJobAsync(
        int deviceId,
        DeviceJob job,
        bool isSuccess,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        if (job.JobType is not (DeviceJobType.UpsertUser or DeviceJobType.DisableUser or DeviceJobType.DeleteUser) ||
            string.IsNullOrWhiteSpace(job.Payload))
        {
            return;
        }

        var payload = JsonSerializer.Deserialize<DeviceUserIdPayload>(job.Payload, JsonOptions);
        if (string.IsNullOrWhiteSpace(payload?.DeviceUserId))
        {
            return;
        }

        var deviceUser = await context.DeviceUsers
            .FirstOrDefaultAsync(
                du => du.DeviceId == deviceId && du.DeviceUserId == payload.DeviceUserId,
                cancellationToken);

        if (deviceUser is null)
        {
            return;
        }

        deviceUser.SyncStatus = !isSuccess
            ? DeviceUserSyncStatus.Failed
            : job.JobType == DeviceJobType.UpsertUser
                ? DeviceUserSyncStatus.Synced
                : DeviceUserSyncStatus.Removed;

        deviceUser.LastSyncedAt = utcNow;
    }

    private async Task<int> IngestOperationalUsersAsync(
        int deviceId,
        string body,
        CancellationToken cancellationToken)
    {
        var parsedUsers = ParseOperLogUsers(body);
        if (parsedUsers.Count == 0)
        {
            return 0;
        }

        var utcNow = timeProvider.GetUtcNow();
        var pins = parsedUsers.Select(u => u.Pin).Distinct().ToList();

        var existingDeviceUsers = await context.DeviceUsers
            .Where(du => du.DeviceId == deviceId && pins.Contains(du.DeviceUserId))
            .ToDictionaryAsync(du => du.DeviceUserId, cancellationToken);

        var numericPins = pins
            .Select(p => int.TryParse(p, out var id) ? (int?)id : null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();

        var lowerPins = pins.Select(p => p.ToLowerInvariant()).ToList();

        var employees = await context.Employees
            .AsNoTracking()
            .Where(e => numericPins.Contains(e.Id) || lowerPins.Contains(e.EmployeeCode.ToLower()))
            .Select(e => new { e.Id, e.EmployeeCode })
            .ToListAsync(cancellationToken);

        var syncedCount = 0;

        foreach (var (pin, privilege) in parsedUsers)
        {
            if (existingDeviceUsers.TryGetValue(pin, out var deviceUser))
            {
                deviceUser.Privilege = privilege;
                deviceUser.SyncStatus = DeviceUserSyncStatus.Synced;
                deviceUser.LastSyncedAt = utcNow;
                syncedCount++;
                continue;
            }

            var matchedEmployee = employees.FirstOrDefault(e =>
                e.Id.ToString() == pin ||
                e.EmployeeCode.Equals(pin, StringComparison.OrdinalIgnoreCase));

            if (matchedEmployee is null)
            {
                continue;
            }

            var newDeviceUser = new DeviceUser
            {
                DeviceId = deviceId,
                EmployeeId = matchedEmployee.Id,
                DeviceUserId = pin,
                Privilege = privilege,
                SyncStatus = DeviceUserSyncStatus.Synced,
                LastSyncedAt = utcNow,
            };

            await context.DeviceUsers.AddAsync(newDeviceUser, cancellationToken);
            existingDeviceUsers[pin] = newDeviceUser;
            syncedCount++;
        }

        if (syncedCount > 0)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        return syncedCount;
    }

    private static List<(string Pin, short Privilege)> ParseOperLogUsers(string body)
    {
        var results = new List<(string, short)>();
        if (string.IsNullOrWhiteSpace(body))
        {
            return results;
        }

        var lines = body.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines)
        {
            if (!line.StartsWith("USER ", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var content = line[5..];
            string? pin = null;
            short privilege = 0;

            foreach (var token in content.Split('\t', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = token.IndexOf('=');
                if (idx <= 0)
                {
                    continue;
                }

                var key = token[..idx].Trim();
                var val = token[(idx + 1)..].Trim();

                if (key.Equals("PIN", StringComparison.OrdinalIgnoreCase))
                {
                    pin = val;
                }
                else if (key.Equals("Pri", StringComparison.OrdinalIgnoreCase) && short.TryParse(val, out var pri))
                {
                    privilege = pri;
                }
            }

            if (!string.IsNullOrWhiteSpace(pin))
            {
                results.Add((pin, privilege));
            }
        }

        return results;
    }

    private static string? FormatAdmsCommand(DeviceJob job)
    {
        switch (job.JobType)
        {
            case DeviceJobType.UpsertUser when !string.IsNullOrWhiteSpace(job.Payload):
            {
                var payload = JsonSerializer.Deserialize<DeviceUserSyncPayload>(job.Payload, JsonOptions);
                if (payload is null || string.IsNullOrWhiteSpace(payload.DeviceUserId))
                {
                    return null;
                }

                var safeName = SanitizeAdmsField(payload.EmployeeName, 24);
                var safeCard = SanitizeAdmsField(payload.CardNumber ?? string.Empty, 32);
                return $"C:{job.Id}:DATA UPDATE USERINFO PIN={payload.DeviceUserId}\tName={safeName}\tPri={payload.Privilege}\tPasswd=\tCard={safeCard}\tGrp=1\tTZ=0000000100000000";
            }

            case DeviceJobType.DisableUser or DeviceJobType.DeleteUser when !string.IsNullOrWhiteSpace(job.Payload):
            {
                var payload = JsonSerializer.Deserialize<DeviceUserIdPayload>(job.Payload, JsonOptions);
                if (payload is null || string.IsNullOrWhiteSpace(payload.DeviceUserId))
                {
                    return null;
                }

                return $"C:{job.Id}:DATA DELETE USERINFO PIN={payload.DeviceUserId}";
            }

            case DeviceJobType.SyncLogs:
                return $"C:{job.Id}:DATA QUERY ATTLOG";

            case DeviceJobType.PullUsers:
                return $"C:{job.Id}:DATA QUERY USERINFO";

            default:
                return null;
        }
    }

    private static string SanitizeAdmsField(string value, int maxLength)
    {
        var cleaned = value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength];
    }

    private static List<DevicePunchRecord> ParseAttendanceLogs(string body)
    {
        var results = new List<DevicePunchRecord>();
        if (string.IsNullOrWhiteSpace(body))
        {
            return results;
        }

        var lines = body.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines)
        {
            var parts = line.Split('\t');
            if (parts.Length < 2 || string.IsNullOrWhiteSpace(parts[0]))
            {
                continue;
            }

            if (!DateTime.TryParse(parts[1], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var localTime))
            {
                continue;
            }

            short inOutState = parts.Length > 2 && short.TryParse(parts[2], out var s) ? s : (short)0;
            short verifyMode = parts.Length > 3 && short.TryParse(parts[3], out var v) ? v : (short)0;

            results.Add(new DevicePunchRecord(
                parts[0].Trim(),
                new DateTimeOffset(localTime).ToUniversalTime(),
                verifyMode,
                inOutState));
        }

        return results;
    }

    private static List<(int JobId, int ReturnCode)> ParseCommandAcks(string body)
    {
        var results = new List<(int, int)>();
        if (string.IsNullOrWhiteSpace(body))
        {
            return results;
        }

        var lines = body.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines)
        {
            int? id = null;
            int? returnCode = null;

            foreach (var pair in line.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = pair.IndexOf('=');
                if (idx <= 0)
                {
                    continue;
                }

                var key = pair[..idx].Trim();
                var val = pair[(idx + 1)..].Trim();

                if (key.Equals("ID", StringComparison.OrdinalIgnoreCase) && int.TryParse(val, out var parsedId))
                {
                    id = parsedId;
                }
                else if (key.Equals("Return", StringComparison.OrdinalIgnoreCase) && int.TryParse(val, out var parsedReturn))
                {
                    returnCode = parsedReturn;
                }
            }

            if (id.HasValue && returnCode.HasValue)
            {
                results.Add((id.Value, returnCode.Value));
            }
        }

        return results;
    }

    private sealed record DeviceUserIdPayload(string DeviceUserId);
}
