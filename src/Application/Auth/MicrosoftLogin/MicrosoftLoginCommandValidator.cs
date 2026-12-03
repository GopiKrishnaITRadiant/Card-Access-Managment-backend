namespace CardAccessManagement.Application.Auth.MicrosoftLogin;

public sealed class MicrosoftLoginCommandValidator : AbstractValidator<MicrosoftLoginCommand>
{
    public MicrosoftLoginCommandValidator()
    {
        RuleFor(x => x.IdToken)
            .NotEmpty()
            .WithMessage("Microsoft ID token is required.");
    }
}
