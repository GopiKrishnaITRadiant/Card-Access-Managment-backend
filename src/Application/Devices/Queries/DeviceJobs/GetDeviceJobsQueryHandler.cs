namespace CardAccessManagement.Application.Devices.Queries.GetDeviceJobs;

using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Dtos;
using CardAccessManagement.Application.Devices.Queries.GetDeviceJobs;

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
