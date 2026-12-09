using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Commands.UpdateDevice;
using CardAccessManagement.Application.Devices.Dtos;
using FluentValidation.Results;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

public sealed class UpdateDeviceCommandHandler(
    IApplicationDbContext context,
    IValidator<UpdateDeviceCommand> validator)
    : ICommandHandler<UpdateDeviceCommand, DeviceDto>
{
    public async Task<DeviceDto> Handle(
        UpdateDeviceCommand command,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var device = await context.Devices
            .FirstOrDefaultAsync(d => d.Id == command.Id, cancellationToken);

        Guard.Against.NotFound(command.Id, device);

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

        device.Name = command.Name.Trim();
        device.LocationId = command.LocationId;
        device.IpAddress = command.IpAddress.Trim();
        device.Port = command.Port;
        device.Protocol = command.Protocol.Trim().ToUpperInvariant();
        device.CommKeySecretName = string.IsNullOrWhiteSpace(command.CommKeySecretName) ? null : command.CommKeySecretName.Trim();
        device.IsActive = command.IsActive;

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