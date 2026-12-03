using System.Text.Json;
using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using FluentValidation.Results;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Devices.Commands.SyncEmployees;

public sealed record SyncEmployeesToDeviceCommand(
    int DeviceId,
    IReadOnlyCollection<int> EmployeeIds,
    short Privilege = 0);

public sealed record SyncEmployeesToDeviceResponse(
    int DeviceId,
    string DeviceName,
    int QueuedCount,
    IReadOnlyList<int> QueuedJobIds,
    IReadOnlyList<int> SkippedInactiveEmployeeIds);

public sealed class SyncEmployeesToDeviceCommandValidator : AbstractValidator<SyncEmployeesToDeviceCommand>
{
    public SyncEmployeesToDeviceCommandValidator()
    {
        RuleFor(x => x.DeviceId).GreaterThan(0);

        RuleFor(x => x.EmployeeIds)
            .NotNull()
            .NotEmpty()
            .WithMessage("At least one employee id must be selected for sync.");

        RuleForEach(x => x.EmployeeIds)
            .GreaterThan(0)
            .WithMessage("All employee ids must be greater than zero.");

        RuleFor(x => x.Privilege)
            .Must(p => p is 0 or 14)
            .WithMessage("Device privilege must be 0 (Normal User) or 14 (Admin).");
    }
}

public sealed class SyncEmployeesToDeviceCommandHandler(
    IApplicationDbContext context,
    IValidator<SyncEmployeesToDeviceCommand> validator,
    IUser currentUser,
    TimeProvider timeProvider)
    : ICommandHandler<SyncEmployeesToDeviceCommand, SyncEmployeesToDeviceResponse>
{
    public async Task<SyncEmployeesToDeviceResponse> Handle(
        SyncEmployeesToDeviceCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var device = await context.Devices
            .FirstOrDefaultAsync(d => d.Id == command.DeviceId, cancellationToken);

        Guard.Against.NotFound(command.DeviceId, device);

        if (!device.IsActive)
        {
            throw new ConflictException($"Device '{device.Name}' (S.N: {device.SerialNumber}) is inactive.");
        }

        var requestedIds = command.EmployeeIds.Distinct().ToList();

        var employees = await context.Employees
            .Include(e => e.Cards.Where(c => c.Status == CardStatus.Active))
            .Where(e => requestedIds.Contains(e.Id))
            .ToListAsync(cancellationToken);

        var foundIds = employees.Select(e => e.Id).ToHashSet();
        var missingIds = requestedIds.Where(id => !foundIds.Contains(id)).ToList();
        if (missingIds.Count > 0)
        {
            throw new ValidationException([
                new ValidationFailure(
                    nameof(command.EmployeeIds),
                    $"Employee id(s) not found: {string.Join(", ", missingIds)}.")
            ]);
        }

        var existingDeviceUsers = await context.DeviceUsers
            .Where(du => du.DeviceId == device.Id && requestedIds.Contains(du.EmployeeId))
            .ToDictionaryAsync(du => du.EmployeeId, cancellationToken);

        var requestedById = await ResolveRequestedByAppUserIdAsync(cancellationToken);
        var utcNow = timeProvider.GetUtcNow();

        var skippedInactiveIds = new List<int>();
        var queuedJobs = new List<DeviceJob>();

        foreach (var employee in employees)
        {
            if (!employee.IsActive)
            {
                skippedInactiveIds.Add(employee.Id);
                continue;
            }

            if (!existingDeviceUsers.TryGetValue(employee.Id, out var deviceUser))
            {
                // System-assigned numeric DeviceUserId ensures compatibility across all eSSL X2008 firmware versions.
                deviceUser = new DeviceUser
                {
                    DeviceId = device.Id,
                    EmployeeId = employee.Id,
                    DeviceUserId = employee.Id.ToString(),
                    Privilege = command.Privilege,
                    SyncStatus = DeviceUserSyncStatus.Pending,
                };

                await context.DeviceUsers.AddAsync(deviceUser, cancellationToken);
            }
            else
            {
                deviceUser.Privilege = command.Privilege;
                deviceUser.SyncStatus = DeviceUserSyncStatus.Pending;
            }

            var activeCardNumber = employee.Cards
                .OrderByDescending(c => c.AssignedAt)
                .Select(c => c.CardNumber)
                .FirstOrDefault();

            var payload = JsonSerializer.Serialize(new DeviceUserSyncPayload(
                employee.Id,
                employee.EmployeeCode,
                employee.EmployeeName,
                deviceUser.DeviceUserId,
                activeCardNumber,
                command.Privilege,
                Enabled: true));

            var job = new DeviceJob
            {
                DeviceId = device.Id,
                JobType = DeviceJobType.UpsertUser,
                Payload = payload,
                Status = DeviceJobStatus.Pending,
                RequestedBy = requestedById,
                RequestedAt = utcNow,
            };

            queuedJobs.Add(job);
            await context.DeviceJobs.AddAsync(job, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);

        return new SyncEmployeesToDeviceResponse(
            device.Id,
            device.Name,
            queuedJobs.Count,
            queuedJobs.Select(j => j.Id).ToList(),
            skippedInactiveIds);
    }

    private async Task<int?> ResolveRequestedByAppUserIdAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(currentUser.Id, out var parsedUserId))
        {
            return null;
        }

        var exists = await context.AppUsers
            .AsNoTracking()
            .AnyAsync(u => u.Id == parsedUserId, cancellationToken);

        return exists ? parsedUserId : null;
    }
}
