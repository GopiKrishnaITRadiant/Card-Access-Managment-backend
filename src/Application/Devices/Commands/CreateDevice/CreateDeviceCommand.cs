using CardAccessManagement.Application.Common.Exceptions;
using CardAccessManagement.Application.Common.Interfaces;
using CardAccessManagement.Domain.Entities;
using FluentValidation.Results;
using ValidationException = CardAccessManagement.Application.Common.Exceptions.ValidationException;

namespace CardAccessManagement.Application.Devices.Commands.CreateDevice;

public sealed record CreateDeviceCommand(
    string Name,
    string SerialNumber,
    string Model,
    int? LocationId,
    string IpAddress,
    int Port = 4370,
    string Protocol = "SDK",
    string? CommKeySecretName = null);

public sealed record DeviceDto(
    int Id,
    string Name,
    string SerialNumber,
    string Model,
    int? LocationId,
    string? LocationName,
    string IpAddress,
    int Port,
    string Protocol,
    string? CommKeySecretName,
    bool IsActive,
    DateTimeOffset? LastLogSyncAt);

public sealed class CreateDeviceCommandValidator : AbstractValidator<CreateDeviceCommand>
{
    public CreateDeviceCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.SerialNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Model).NotEmpty().MaximumLength(100);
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
