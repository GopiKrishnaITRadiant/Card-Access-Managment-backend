using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;

namespace CardAccessManagement.Application.Devices.Commands.PullUsers;

public sealed record QueuePullDeviceUsersCommand(int DeviceId);

public sealed record QueuePullDeviceUsersResponse(int JobId, int DeviceId, string Status);

public sealed class QueuePullDeviceUsersCommandHandler(
    IApplicationDbContext context,
    IUser currentUser,
    TimeProvider timeProvider)
    : ICommandHandler<QueuePullDeviceUsersCommand, QueuePullDeviceUsersResponse>
{
    public async Task<QueuePullDeviceUsersResponse> Handle(
        QueuePullDeviceUsersCommand command,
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
            JobType = DeviceJobType.PullUsers,
            Status = DeviceJobStatus.Pending,
            RequestedBy = requestedById,
            RequestedAt = timeProvider.GetUtcNow(),
        };

        await context.DeviceJobs.AddAsync(job, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new QueuePullDeviceUsersResponse(job.Id, device.Id, job.Status.ToString());
    }
}
