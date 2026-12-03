namespace CardAccessManagement.Application.Employees.Commands.InactiveEmployee;

public sealed class InactiveEmployeeCommandValidator : AbstractValidator<InactiveEmployeeCommand>
{
    public InactiveEmployeeCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0)
            .WithMessage("Employee id must be greater than zero.");

        RuleFor(x => x.Status)
            .Must(s => !string.IsNullOrWhiteSpace(s))
            .WithMessage("Status cannot be whitespace.")
            .MaximumLength(50)
            .When(x => x.Status is not null);
    }
}
