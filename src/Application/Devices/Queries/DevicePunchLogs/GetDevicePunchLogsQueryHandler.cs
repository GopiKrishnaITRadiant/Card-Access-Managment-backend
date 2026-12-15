namespace CardAccessManagement.Application.Devices.Queries;

using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Dtos;
using CardAccessManagement.Application.Devices.Queries;

public sealed class GetDevicePunchLogsQueryHandler(IApplicationDbContext context)
    : IQueryHandler<GetDevicePunchLogsQuery, IReadOnlyList<DevicePunchLogDto>>
{
    public async Task<IReadOnlyList<DevicePunchLogDto>> Handle(
        GetDevicePunchLogsQuery query,
        CancellationToken cancellationToken = default)
    {
        var deviceExists = await context.Devices
            .AsNoTracking()
            .AnyAsync(d => d.Id == query.DeviceId, cancellationToken);

        if (!deviceExists)
        {
            throw new NotFoundException(query.DeviceId.ToString(), nameof(Domain.Entities.Device));
        }

        var take = Math.Clamp(query.Take, 1, 500);
        var logs = context.PunchLogs
            .AsNoTracking()
            .Where(p => p.DeviceId == query.DeviceId);

        if (query.From.HasValue)
        {
            var fromUtc = query.From.Value.ToUniversalTime();
            logs = logs.Where(p => p.PunchTime >= fromUtc);
        }

        if (query.To.HasValue)
        {
            var toUtc = query.To.Value.ToUniversalTime();
            logs = logs.Where(p => p.PunchTime <= toUtc);
        }

        return await logs
            .OrderByDescending(p => p.PunchTime)
            .Take(take)
            .Select(p => new DevicePunchLogDto(
                p.Id,
                p.DeviceId,
                p.DeviceUserId,
                p.EmployeeId,
                p.Employee != null ? p.Employee.EmployeeCode : null,
                p.Employee != null ? p.Employee.EmployeeName : null,
                p.PunchTime,
                p.VerifyMode,
                p.InOutState,
                p.ReceivedAt))
            .ToListAsync(cancellationToken);
    }
}
