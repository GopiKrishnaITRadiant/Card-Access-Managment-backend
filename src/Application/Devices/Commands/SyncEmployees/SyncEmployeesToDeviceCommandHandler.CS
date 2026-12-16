namespace CardAccessManagement.Application.Devices.Commands.SyncEmployees;

using System.Text.Json;
using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using CardAccessManagement.Domain.Enums;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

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
        // ---------- 1. Validate input ----------
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        // ---------- 2. Device ----------
        var device = await context.Devices
            .FirstOrDefaultAsync(d => d.Id == command.DeviceId, cancellationToken);

        Guard.Against.NotFound(command.DeviceId, device);

        if (!device.IsActive)
        {
            throw new ConflictException(
                $"Device '{device.Name}' (S.N: {device.SerialNumber}) is inactive.");
        }

        // ---------- 3. Requested employees + card numbers ----------
        var requested = command.Employees
            .Select(i => new { i.EmployeeId, CardNumber = i.CardNumber.Trim() })
            .ToList();

        var requestedIds = requested.Select(r => r.EmployeeId).ToList();
        var cardByEmployee = requested.ToDictionary(r => r.EmployeeId, r => r.CardNumber);
        var cardNumbers = requested.Select(r => r.CardNumber).Distinct().ToList();

        // Load employees with all their LIVE cards (Pending or Active)
        var employees = await context.Employees
            .Include(e => e.Cards.Where(c => c.Status != CardStatus.Inactive))
            .Where(e => requestedIds.Contains(e.Id))
            .ToListAsync(cancellationToken);

        var foundIds = employees.Select(e => e.Id).ToHashSet();
        var missingIds = requestedIds.Where(id => !foundIds.Contains(id)).ToList();
        if (missingIds.Count > 0)
        {
            throw new ValidationException([
                new ValidationFailure(
                    nameof(command.Employees),
                    $"Employee id(s) not found: {string.Join(", ", missingIds)}.")
            ]);
        }

        var requestedById = await ResolveRequestedByAppUserIdAsync(cancellationToken);
        var utcNow = timeProvider.GetUtcNow();

        var skippedInactiveIds = employees
            .Where(e => !e.IsActive)
            .Select(e => e.Id)
            .ToList();

        var activeEmployees = employees.Where(e => e.IsActive).ToList();

        // ---------- 4. Is any requested card live on a DIFFERENT employee? ----------
        var holders = await context.EmployeeCards
            .Include(c => c.Employee)
            .Where(c => cardNumbers.Contains(c.CardNumber)
                     && c.Status != CardStatus.Inactive
                     && !requestedIds.Contains(c.EmployeeId))
            .ToListAsync(cancellationToken);

        var failures = new List<ValidationFailure>();
        var cardsToFree = new List<EmployeeCard>();

        foreach (var holder in holders)
        {
            if (holder.Employee.IsActive)
            {
                failures.Add(new ValidationFailure(
                    nameof(command.Employees),
                    $"Card {holder.CardNumber} is already assigned to active employee " +
                    $"{holder.Employee.EmployeeCode} ({holder.Employee.EmployeeName})."));
            }
            else
            {
                // Held by an inactive employee: free it so the unique index does not block us
                cardsToFree.Add(holder);
            }
        }

        if (failures.Count > 0)
        {
            // Nothing has been changed yet
            throw new ValidationException(failures);
        }

        // ---------- 5. Existing DeviceUsers for this device ----------
        var existingDeviceUsers = await context.DeviceUsers
            .Where(du => du.DeviceId == device.Id && requestedIds.Contains(du.EmployeeId))
            .ToDictionaryAsync(du => du.EmployeeId, cancellationToken);

        // ---------- 6. Phase 1: retire cards that are being replaced / freed ----------
        // PostgreSQL checks a unique index per row, so old rows must be deactivated
        // (and saved) before the new rows are inserted.
        var newCards = new List<EmployeeCard>();

        foreach (var employee in activeEmployees)
        {
            var cardNumber = cardByEmployee[employee.Id];
            var sameCard = employee.Cards.FirstOrDefault(c => c.CardNumber == cardNumber);

            if (sameCard is not null)
            {
                continue; // employee already holds this card, reuse it
            }

            foreach (var old in employee.Cards)
            {
                old.Status = CardStatus.Inactive;
                old.DeactivatedAt = utcNow;
            }

            newCards.Add(new EmployeeCard
            {
                EmployeeId = employee.Id,
                CardNumber = cardNumber,
                Status = CardStatus.Pending, // becomes Active when the device acknowledges
                AssignedBy = requestedById,
                AssignedAt = utcNow,
            });
        }

        foreach (var card in cardsToFree)
        {
            card.Status = CardStatus.Inactive;
            card.DeactivatedAt = utcNow;
        }

        // ---------- 7. Phase 2: new cards, DeviceUsers and jobs ----------
        var queuedJobs = new List<DeviceJob>();

        foreach (var employee in activeEmployees)
        {
            var cardNumber = cardByEmployee[employee.Id];

            if (!existingDeviceUsers.TryGetValue(employee.Id, out var deviceUser))
            {
                // System-assigned numeric DeviceUserId keeps compatibility with eSSL X2008 firmware.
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

            var payload = JsonSerializer.Serialize(new DeviceUserSyncPayload(
                employee.Id,
                employee.EmployeeCode,
                employee.EmployeeName,
                deviceUser.DeviceUserId,
                cardNumber,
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

        // ---------- 8. Save in two steps inside one transaction ----------

        var strategy = context.Database.CreateExecutionStrategy();

        try
        {
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await context.Database.BeginTransactionAsync(cancellationToken);

                try
                {
                    // Step A: Save card deactivations first
                    await context.SaveChangesAsync(cancellationToken);

                    // Step B: Insert new cards
                    if (newCards.Count > 0)
                    {
                        await context.EmployeeCards.AddRangeAsync(
                            newCards,
                            cancellationToken);
                    }

                    // Save new cards, DeviceUsers and DeviceJobs
                    await context.SaveChangesAsync(cancellationToken);

                    // Commit transaction
                    await transaction.CommitAsync(cancellationToken);
                }
                catch
                {
                    await transaction.RollbackAsync(cancellationToken);
                    throw;
                }
            });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is Npgsql.PostgresException
            {
                SqlState: "23505"
            })
        {
            throw new ConflictException(
                "A card was assigned to another employee at the same time. Please retry.");
        }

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