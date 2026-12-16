
namespace CardAccessManagement.Application.Devices.Commands.SyncEmployees;

public sealed class SyncEmployeesToDeviceCommandValidator : AbstractValidator<SyncEmployeesToDeviceCommand>
{
    public SyncEmployeesToDeviceCommandValidator()
    {
        RuleFor(x => x.DeviceId).GreaterThan(0);

        RuleFor(x => x.Employees)
            .NotNull().NotEmpty()
            .WithMessage("At least one employee must be selected for sync.");

        RuleForEach(x => x.Employees).ChildRules(e =>
        {
            e.RuleFor(i => i.EmployeeId).GreaterThan(0);
            e.RuleFor(i => i.CardNumber)
                .NotEmpty().WithMessage("Card number is required.")
                .Matches(@"^\d{1,10}$").WithMessage("Card number must be numeric, up to 10 digits.");
        });

        RuleFor(x => x.Employees)
            .Must(l => l.Select(i => i.EmployeeId).Distinct().Count() == l.Count)
            .WithMessage("An employee appears more than once.")
            .Must(l => l.Select(i => i.CardNumber.Trim()).Distinct().Count() == l.Count)
            .WithMessage("The same card number is given to more than one employee in this request.");

        RuleFor(x => x.Privilege)
            .Must(p => p is 0 or 14)
            .WithMessage("Device privilege must be 0 (Normal User) or 14 (Admin).");
    }
}