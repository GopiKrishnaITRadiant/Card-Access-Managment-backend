using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Devices.Dtos;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using FluentValidation.Results;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Devices.Commands.CreateDevice;

public sealed class CreateDeviceCommandHandler(
    IApplicationDbContext context,
    IValidator<CreateDeviceCommand> validator)
    : ICommandHandler<CreateDeviceCommand, DeviceDto>
{
    public async Task<DeviceDto> Handle(
        CreateDeviceCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var serialNumber = command.SerialNumber.Trim();
        var duplicateExists = await context.Devices
            .AsNoTracking()
            .AnyAsync(d => d.SerialNumber.ToLower() == serialNumber.ToLower(), cancellationToken);

        if (duplicateExists)
        {
            throw new ConflictException($"A device with serial number '{serialNumber}' already exists.");
        }

        string? locationName = null;
        if (command.LocationId.HasValue)
        {
            var location = await context.Locations
                .AsNoTracking()
                .Where(l => l.Id == command.LocationId.Value)
                .Select(l => new { l.Name, l.IsActive })
                .FirstOrDefaultAsync(cancellationToken);

            if (location is null)
            {
                throw new ValidationException([
                    new ValidationFailure(nameof(command.LocationId), $"Location with id '{command.LocationId.Value}' was not found.")
                ]);
            }

            if (!location.IsActive)
            {
                throw new ValidationException([
                    new ValidationFailure(nameof(command.LocationId), $"Location with id '{command.LocationId.Value}' is inactive.")
                ]);
            }

            locationName = location.Name;
        }

        var device = new Device
        {
            Name = command.Name.Trim(),
            SerialNumber = serialNumber,
            Model = command.Model.Trim(),
            LocationId = command.LocationId,
            IpAddress = command.IpAddress.Trim(),
            Port = command.Port,
            Protocol = command.Protocol.Trim().ToUpperInvariant(),
            CommKeySecretName = string.IsNullOrWhiteSpace(command.CommKeySecretName) ? null : command.CommKeySecretName.Trim(),
            IsActive = true,
        };

        await context.Devices.AddAsync(device, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new DeviceDto(
            device.Id,
            device.Name,
            device.SerialNumber,
            device.Model,
            device.LocationId,
            locationName,
            device.IpAddress,
            device.Port,
            device.Protocol,
            device.CommKeySecretName,
            device.IsActive,
            device.LastLogSyncAt);
    }
}
