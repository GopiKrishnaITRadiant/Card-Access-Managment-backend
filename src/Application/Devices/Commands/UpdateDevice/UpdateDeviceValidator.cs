namespace CardAccessManagement.Application.Devices.Commands.UpdateDevice;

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