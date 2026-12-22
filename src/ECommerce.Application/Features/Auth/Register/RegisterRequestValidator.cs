using FluentValidation;

namespace ECommerce.Application.Features.Auth.Register;

/// <summary>
/// Requires a syntactically valid email and a 12-128 character password without imposing composition rules.
/// </summary>
public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(320);

        RuleFor(request => request.Password)
            .NotEmpty()
            .Must(password => !string.IsNullOrWhiteSpace(password))
            .MinimumLength(12)
            .MaximumLength(128);

        RuleFor(request => request.ConfirmPassword)
            .Equal(request => request.Password)
            .WithMessage("Password confirmation must match the password.");
    }
}
