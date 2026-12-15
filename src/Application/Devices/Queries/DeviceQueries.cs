using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Dtos;

namespace CardAccessManagement.Application.Devices.Queries;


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
