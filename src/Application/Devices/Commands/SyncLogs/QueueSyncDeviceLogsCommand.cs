using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Devices.Commands.SyncLogs;

public sealed record QueueSyncDeviceLogsCommand(int DeviceId);

public sealed record QueueSyncDeviceLogsResponse(int JobId, int DeviceId, string Status);

public sealed class QueueSyncDeviceLogsCommandHandler(
    IApplicationDbContext context,
    IUser currentUser,
    TimeProvider timeProvider)
    : ICommandHandler<QueueSyncDeviceLogsCommand, QueueSyncDeviceLogsResponse>
{
    public async Task<QueueSyncDeviceLogsResponse> Handle(
        QueueSyncDeviceLogsCommand command,
        CancellationToken cancellationToken = default)
    {
        var device = await context.Devices
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == command.DeviceId, cancellationToken);

        Guard.Against.NotFound(command.DeviceId, device);

        if (!device.IsActive)
        {
            throw new ConflictException($"Device '{device.Name}' is inactive.");
        }

        int? requestedById = null;
        if (int.TryParse(currentUser.Id, out var parsedId) &&
            await context.AppUsers.AsNoTracking().AnyAsync(u => u.Id == parsedId, cancellationToken))
        {
            requestedById = parsedId;
        }

        var job = new DeviceJob
        {
            DeviceId = device.Id,
            JobType = DeviceJobType.SyncLogs,
            Status = DeviceJobStatus.Pending,
            RequestedBy = requestedById,
            RequestedAt = timeProvider.GetUtcNow(),
        };

        await context.DeviceJobs.AddAsync(job, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new QueueSyncDeviceLogsResponse(job.Id, device.Id, job.Status.ToString());
    }
}
