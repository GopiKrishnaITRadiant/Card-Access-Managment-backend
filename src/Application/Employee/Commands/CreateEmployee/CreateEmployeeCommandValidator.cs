namespace CardAccessManagement.Application.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.EmployeeCode)
            .NotEmpty()
            .WithMessage("Employee code is required.")
            .Must(code => !string.IsNullOrWhiteSpace(code))
            .WithMessage("Employee code cannot be whitespace.")
            .MaximumLength(100);

        RuleFor(x => x.EmployeeName)
            .NotEmpty()
            .WithMessage("Employee name is required.")
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithMessage("Employee name cannot be whitespace.")
            .MaximumLength(200);

        RuleFor(x => x.CompanyId).GreaterThan(0);
        RuleFor(x => x.DepartmentId).GreaterThan(0);
        RuleFor(x => x.EmploymentTypeId).GreaterThan(0);
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.HolidayGroupId).GreaterThan(0);
        RuleFor(x => x.ShiftGroupId).GreaterThan(0);
        RuleFor(x => x.ShiftRosterId).GreaterThan(0);

        RuleFor(x => x.DesignationId)
            .GreaterThan(0)
            .When(x => x.DesignationId.HasValue);

        RuleFor(x => x.GradeId)
            .GreaterThan(0)
            .When(x => x.GradeId.HasValue);

        RuleFor(x => x.LocationId)
            .GreaterThan(0)
            .When(x => x.LocationId.HasValue);

        RuleFor(x => x.TeamId)
            .GreaterThan(0)
            .When(x => x.TeamId.HasValue);

        RuleFor(x => x.Gender).IsInEnum();

        RuleFor(x => x.DateOfJoining)
            .NotEqual(default(DateOnly))
            .WithMessage("Date of joining is required.");

        RuleFor(x => x.DateOfConfirmation)
            .GreaterThanOrEqualTo(x => x.DateOfJoining)
            .When(x => x.DateOfConfirmation.HasValue)
            .WithMessage("Date of confirmation cannot be earlier than date of joining.");

        RuleFor(x => x.PhotoBlobPath)
            .MaximumLength(2048)
            .When(x => !string.IsNullOrWhiteSpace(x.PhotoBlobPath));
    }
}
