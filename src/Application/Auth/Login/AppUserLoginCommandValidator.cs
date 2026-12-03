namespace CardAccessManagement.Application.Auth.Login;

public sealed class AppUserLoginCommandValidator : AbstractValidator<AppUserLoginCommand>
{
    public AppUserLoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email is required.")
            .EmailAddress()
            .WithMessage("A valid email address is required.")
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("Password is required.")
            .MaximumLength(256);
    }
}
