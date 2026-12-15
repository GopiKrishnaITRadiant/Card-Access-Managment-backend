

using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Dtos;
using CardAccessManagement.Application.Devices.Queries;

namespace CardAccessManagement.Application.Devices.Queries.GetDeviceUsersQuery;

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