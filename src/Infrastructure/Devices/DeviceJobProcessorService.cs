using System.Text.Json;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using CardAccessManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CardAccessManagement.Infrastructure.Devices;

public sealed class DeviceJobProcessorService(
    IServiceScopeFactory scopeFactory,
    IDeviceSdkClient deviceClient,
    IConfiguration configuration,
    IOptions<DeviceSyncOptions> options,
    TimeProvider timeProvider,
    ILogger<DeviceJobProcessorService> logger) : BackgroundService
{
    private readonly DeviceSyncOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("DeviceJobProcessorService is disabled via DeviceSync:Enabled.");
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.PollIntervalSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingJobsBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error in DeviceJobProcessorService loop.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task ProcessPendingJobsBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var pendingJobs = await context.DeviceJobs
            .Include(j => j.Device)
            .Where(j => j.Status == DeviceJobStatus.Pending
                     && j.Attempts < _options.MaxAttempts
                     && j.Device.IsActive)
            .OrderBy(j => j.RequestedAt)
            .Take(25)
            .ToListAsync(cancellationToken);

        if (pendingJobs.Count == 0)
        {
            return;
        }

        foreach (var job in pendingJobs)
        {
            job.Status = DeviceJobStatus.Running;
        }
        await context.SaveChangesAsync(cancellationToken);

        foreach (var deviceGroup in pendingJobs.GroupBy(j => j.DeviceId))
        {
            var device = deviceGroup.First().Device;
            var connection = new DeviceConnectionInfo(
                device.Id,
                device.SerialNumber,
                device.IpAddress,
                device.Port,
                ResolveCommKey(device.CommKeySecretName));

            foreach (var job in deviceGroup)
            {
                await ProcessSingleJobAsync(context, device, connection, job, cancellationToken);
            }
        }
    }

    private async Task ProcessSingleJobAsync(
        ApplicationDbContext context,
        Device device,
        DeviceConnectionInfo connection,
        DeviceJob job,
        CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow();

        try
        {
            switch (job.JobType)
            {
                case DeviceJobType.UpsertUser:
                {
                    var payload = DeserializePayload<DeviceUserSyncPayload>(job.Payload);
                    await deviceClient.UpsertUserAsync(connection, payload, cancellationToken);

                    await UpdateDeviceUserSyncStatusAsync(
                        context,
                        device.Id,
                        payload.DeviceUserId,
                        DeviceUserSyncStatus.Synced,
                        utcNow,
                        cancellationToken);
                    break;
                }

                case DeviceJobType.DisableUser:
                {
                    var payload = DeserializePayload<DeviceUserIdPayload>(job.Payload);
                    await deviceClient.DisableUserAsync(connection, payload.DeviceUserId, cancellationToken);

                    await UpdateDeviceUserSyncStatusAsync(
                        context,
                        device.Id,
                        payload.DeviceUserId,
                        DeviceUserSyncStatus.Removed,
                        utcNow,
                        cancellationToken);
                    break;
                }

                case DeviceJobType.DeleteUser:
                {
                    var payload = DeserializePayload<DeviceUserIdPayload>(job.Payload);
                    await deviceClient.DeleteUserAsync(connection, payload.DeviceUserId, cancellationToken);

                    await UpdateDeviceUserSyncStatusAsync(
                        context,
                        device.Id,
                        payload.DeviceUserId,
                        DeviceUserSyncStatus.Removed,
                        utcNow,
                        cancellationToken);
                    break;
                }

                case DeviceJobType.SyncLogs:
                {
                    var records = await deviceClient.FetchPunchLogsAsync(connection, cancellationToken);
                    await SavePunchLogsAsync(context, device, records, utcNow, cancellationToken);
                    break;
                }

                default:
                    throw new NotSupportedException($"Unsupported DeviceJobType '{job.JobType}'.");
            }

            job.Status = DeviceJobStatus.Completed;
            job.CompletedAt = utcNow;
            job.ErrorMessage = null;
        }
        catch (Exception ex)
        {
            job.Attempts += 1;
            job.ErrorMessage = ex.Message.Length <= 4000 ? ex.Message : ex.Message[..4000];
            job.Status = job.Attempts >= _options.MaxAttempts
                ? DeviceJobStatus.Failed
                : DeviceJobStatus.Pending;

            logger.LogWarning(
                ex,
                "DeviceJob {JobId} ({JobType}) for device {SerialNumber} failed (attempt {Attempts}/{MaxAttempts}).",
                job.Id,
                job.JobType,
                device.SerialNumber,
                job.Attempts,
                _options.MaxAttempts);

            if (job.Status == DeviceJobStatus.Failed &&
                job.JobType is DeviceJobType.UpsertUser or DeviceJobType.DisableUser or DeviceJobType.DeleteUser &&
                !string.IsNullOrWhiteSpace(job.Payload))
            {
                var userPayload = JsonSerializer.Deserialize<DeviceUserIdPayload>(job.Payload, JsonOptions);
                if (!string.IsNullOrWhiteSpace(userPayload?.DeviceUserId))
                {
                    await UpdateDeviceUserSyncStatusAsync(
                        context,
                        device.Id,
                        userPayload.DeviceUserId,
                        DeviceUserSyncStatus.Failed,
                        utcNow,
                        cancellationToken);
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task UpdateDeviceUserSyncStatusAsync(
        ApplicationDbContext context,
        int deviceId,
        string deviceUserId,
        DeviceUserSyncStatus status,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        var deviceUser = await context.DeviceUsers
            .FirstOrDefaultAsync(
                du => du.DeviceId == deviceId && du.DeviceUserId == deviceUserId,
                cancellationToken);

        if (deviceUser is not null)
        {
            deviceUser.SyncStatus = status;
            deviceUser.LastSyncedAt = utcNow;
        }
    }

    private static async Task SavePunchLogsAsync(
        ApplicationDbContext context,
        Device device,
        IReadOnlyList<DevicePunchRecord> records,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        if (records.Count == 0)
        {
            device.LastLogSyncAt = utcNow;
            return;
        }

        var userMap = await context.DeviceUsers
            .AsNoTracking()
            .Where(du => du.DeviceId == device.Id)
            .ToDictionaryAsync(du => du.DeviceUserId, du => du.EmployeeId, cancellationToken);

        var minTime = records.Min(r => r.PunchTime);
        var maxTime = records.Max(r => r.PunchTime);

        var existingKeys = await context.PunchLogs
            .AsNoTracking()
            .Where(p => p.DeviceId == device.Id && p.PunchTime >= minTime && p.PunchTime <= maxTime)
            .Select(p => new { p.DeviceUserId, p.PunchTime })
            .ToListAsync(cancellationToken);

        var knownPunches = existingKeys
            .Select(k => (k.DeviceUserId, k.PunchTime))
            .ToHashSet();

        foreach (var record in records)
        {
            if (!knownPunches.Add((record.DeviceUserId, record.PunchTime)))
            {
                continue;
            }

            userMap.TryGetValue(record.DeviceUserId, out var employeeId);

            await context.PunchLogs.AddAsync(new PunchLog
            {
                DeviceId = device.Id,
                DeviceUserId = record.DeviceUserId,
                EmployeeId = employeeId == 0 ? null : employeeId,
                PunchTime = record.PunchTime,
                VerifyMode = record.VerifyMode,
                InOutState = record.InOutState,
                ReceivedAt = utcNow,
            }, cancellationToken);
        }

        device.LastLogSyncAt = utcNow;
    }

    private int ResolveCommKey(string? secretName)
    {
        if (string.IsNullOrWhiteSpace(secretName))
        {
            return 0;
        }

        var value = configuration[secretName] ?? configuration[$"DeviceCommKeys:{secretName}"];
        return int.TryParse(value, out var commKey) ? commKey : 0;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static T DeserializePayload<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new InvalidOperationException("DeviceJob payload is empty.");
        }

        return JsonSerializer.Deserialize<T>(json, JsonOptions)
            ?? throw new InvalidOperationException($"Failed to deserialize DeviceJob payload to {typeof(T).Name}.");
    }

    private sealed record DeviceUserIdPayload(string DeviceUserId);
}
