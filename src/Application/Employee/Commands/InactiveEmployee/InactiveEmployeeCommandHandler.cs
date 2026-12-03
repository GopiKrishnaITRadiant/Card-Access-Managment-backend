using System.Text.Json;
using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using FluentValidation.Results;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Employees.Commands.InactiveEmployee;

public sealed class InactiveEmployeeCommandHandler(
    IApplicationDbContext context,
    IValidator<InactiveEmployeeCommand> validator,
    IUser currentUser,
    TimeProvider timeProvider)
    : ICommandHandler<InactiveEmployeeCommand, InactiveEmployeeResponse>
{
    public async Task<InactiveEmployeeResponse> Handle(
        InactiveEmployeeCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var employee = await context.Employees
            .Include(e => e.Cards.Where(c => c.Status == CardStatus.Active || c.Status == CardStatus.Pending))
            .Include(e => e.DeviceUsers.Where(du => du.SyncStatus != DeviceUserSyncStatus.Removed))
            .FirstOrDefaultAsync(e => e.Id == command.Id, cancellationToken);

        Guard.Against.NotFound(command.Id, employee);

        if (!employee.IsActive)
        {
            throw new ConflictException(
                $"Employee '{employee.EmployeeCode}' (id: {employee.Id}) is already inactive.");
        }

        if (command.DateOfResigning.HasValue && command.DateOfResigning.Value < employee.DateOfJoining)
        {
            throw new ValidationException([
                new ValidationFailure(
                    nameof(command.DateOfResigning),
                    "Date of resigning cannot be earlier than date of joining.")
            ]);
        }

        var utcNow = timeProvider.GetUtcNow();

        employee.IsActive = false;
        employee.Status = string.IsNullOrWhiteSpace(command.Status) ? "Inactive" : command.Status.Trim();
        employee.DateOfResigning = command.DateOfResigning ?? DateOnly.FromDateTime(utcNow.UtcDateTime);

        var deactivatedCardsCount = DeactivateEmployeeCards(employee.Cards, utcNow);
        var queuedJobsCount = await QueueDisableDeviceJobsAsync(employee, utcNow, cancellationToken);
        await DeactivateLinkedAppUsersAsync(employee.Id, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);

        return new InactiveEmployeeResponse(
            employee.Id,
            employee.EmployeeCode,
            employee.EmployeeName,
            employee.IsActive,
            employee.Status,
            employee.DateOfResigning,
            deactivatedCardsCount,
            queuedJobsCount);
    }

    private static int DeactivateEmployeeCards(ICollection<EmployeeCard> cards, DateTimeOffset utcNow)
    {
        foreach (var card in cards)
        {
            card.Status = CardStatus.Inactive;
            card.DeactivatedAt = utcNow;
        }

        return cards.Count;
    }

    private async Task<int> QueueDisableDeviceJobsAsync(
        Domain.Entities.Employee employee,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken)
    {
        if (employee.DeviceUsers.Count == 0)
        {
            return 0;
        }

        var requestedById = await ResolveRequestedByAppUserIdAsync(cancellationToken);

        foreach (var deviceUser in employee.DeviceUsers)
        {
            var payload = JsonSerializer.Serialize(new
            {
                employeeId = employee.Id,
                employeeCode = employee.EmployeeCode,
                deviceUserId = deviceUser.DeviceUserId,
            });

            context.DeviceJobs.Add(new DeviceJob
            {
                DeviceId = deviceUser.DeviceId,
                JobType = DeviceJobType.DisableUser,
                Payload = payload,
                Status = DeviceJobStatus.Pending,
                RequestedBy = requestedById,
                RequestedAt = utcNow,
            });
        }

        return employee.DeviceUsers.Count;
    }

    private async Task DeactivateLinkedAppUsersAsync(int employeeId, CancellationToken cancellationToken)
    {
        var linkedUsers = await context.AppUsers
            .Where(u => u.EmployeeId == employeeId && u.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var appUser in linkedUsers)
        {
            appUser.IsActive = false;
        }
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
