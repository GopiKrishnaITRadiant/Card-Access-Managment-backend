
namespace CardAccessManagement.Application.Devices.Commands.SyncEmployees;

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