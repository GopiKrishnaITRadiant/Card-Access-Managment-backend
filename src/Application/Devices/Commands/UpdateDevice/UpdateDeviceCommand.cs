using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Application.Devices.Commands.CreateDevice;
using FluentValidation.Results;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Devices.Commands.UpdateDevice;

public sealed record UpdateDeviceCommand(
    int Id,
    string Name,
    int? LocationId,
    string IpAddress,
    int Port,
    string Protocol,
    string? CommKeySecretName,
    bool IsActive);

public sealed class UpdateDeviceCommandValidator : AbstractValidator<UpdateDeviceCommand>
{
    public UpdateDeviceCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.IpAddress)
            .NotEmpty()
            .MaximumLength(45)
            .Must(ip => System.Net.IPAddress.TryParse(ip.Trim(), out _))
            .WithMessage("A valid IPv4 or IPv6 address is required.");
        RuleFor(x => x.Port).InclusiveBetween(1, 65535);
        RuleFor(x => x.Protocol)
            .NotEmpty()
            .MaximumLength(50)
            .Must(p => p.Equals("SDK", StringComparison.OrdinalIgnoreCase)
                    || p.Equals("ADMS", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Protocol must be 'SDK' or 'ADMS'.");
        RuleFor(x => x.LocationId).GreaterThan(0).When(x => x.LocationId.HasValue);
        RuleFor(x => x.CommKeySecretName).MaximumLength(256).When(x => !string.IsNullOrWhiteSpace(x.CommKeySecretName));
    }
}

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
