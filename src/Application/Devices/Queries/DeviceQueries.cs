using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Commands.CreateDevice;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Devices.Queries;

public sealed record GetDevicesQuery;

public sealed record GetDeviceUsersQuery(int DeviceId, DeviceUserSyncStatus? SyncStatus = null);

public sealed record DeviceUserStatusDto(
    int Id,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string DeviceUserId,
    short Privilege,
    string SyncStatus,
    DateTimeOffset? LastSyncedAt);

public sealed record GetDeviceJobsQuery(int DeviceId, DeviceJobStatus? Status = null, int Take = 50);

public sealed record DeviceJobDto(
    int Id,
    int DeviceId,
    string JobType,
    string Status,
    int Attempts,
    string? ErrorMessage,
    DateTimeOffset RequestedAt,
    DateTimeOffset? CompletedAt);

public sealed class GetDevicesQueryHandler(IApplicationDbContext context)
    : IQueryHandler<GetDevicesQuery, IReadOnlyList<DeviceDto>>
{
    public async Task<IReadOnlyList<DeviceDto>> Handle(
        GetDevicesQuery query,
        CancellationToken cancellationToken = default)
    {
        return await context.Devices
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .Select(d => new DeviceDto(
                d.Id,
                d.Name,
                d.SerialNumber,
                d.Model,
                d.LocationId,
                d.Location != null ? d.Location.Name : null,
                d.IpAddress,
                d.Port,
                d.Protocol,
                d.CommKeySecretName,
                d.IsActive,
                d.LastLogSyncAt))
            .ToListAsync(cancellationToken);
    }
}

public sealed class GetDeviceUsersQueryHandler(IApplicationDbContext context)
    : IQueryHandler<GetDeviceUsersQuery, IReadOnlyList<DeviceUserStatusDto>>
{
    public async Task<IReadOnlyList<DeviceUserStatusDto>> Handle(
        GetDeviceUsersQuery query,
        CancellationToken cancellationToken = default)
    {
        var deviceExists = await context.Devices
            .AsNoTracking()
            .AnyAsync(d => d.Id == query.DeviceId, cancellationToken);

        if (!deviceExists)
        {
            throw new NotFoundException(query.DeviceId.ToString(), nameof(Domain.Entities.Device));
        }

        var deviceUsers = context.DeviceUsers
            .AsNoTracking()
            .Where(du => du.DeviceId == query.DeviceId);

        if (query.SyncStatus.HasValue)
        {
            deviceUsers = deviceUsers.Where(du => du.SyncStatus == query.SyncStatus.Value);
        }

        return await deviceUsers
            .OrderBy(du => du.Employee.EmployeeName)
            .Select(du => new DeviceUserStatusDto(
                du.Id,
                du.EmployeeId,
                du.Employee.EmployeeCode,
                du.Employee.EmployeeName,
                du.DeviceUserId,
                du.Privilege,
                du.SyncStatus.ToString(),
                du.LastSyncedAt))
            .ToListAsync(cancellationToken);
    }
}

public sealed class GetDeviceJobsQueryHandler(IApplicationDbContext context)
    : IQueryHandler<GetDeviceJobsQuery, IReadOnlyList<DeviceJobDto>>
{
    public async Task<IReadOnlyList<DeviceJobDto>> Handle(
        GetDeviceJobsQuery query,
        CancellationToken cancellationToken = default)
    {
        var deviceExists = await context.Devices
            .AsNoTracking()
            .AnyAsync(d => d.Id == query.DeviceId, cancellationToken);

        if (!deviceExists)
        {
            throw new NotFoundException(query.DeviceId.ToString(), nameof(Domain.Entities.Device));
        }

        var take = Math.Clamp(query.Take, 1, 200);
        var jobs = context.DeviceJobs
            .AsNoTracking()
            .Where(j => j.DeviceId == query.DeviceId);

        if (query.Status.HasValue)
        {
            jobs = jobs.Where(j => j.Status == query.Status.Value);
        }

        return await jobs
            .OrderByDescending(j => j.RequestedAt)
            .Take(take)
            .Select(j => new DeviceJobDto(
                j.Id,
                j.DeviceId,
                j.JobType.ToString(),
                j.Status.ToString(),
                j.Attempts,
                j.ErrorMessage,
                j.RequestedAt,
                j.CompletedAt))
            .ToListAsync(cancellationToken);
    }
}
