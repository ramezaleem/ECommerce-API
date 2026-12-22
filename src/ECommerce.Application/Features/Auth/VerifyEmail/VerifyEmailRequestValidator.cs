using FluentValidation;
namespace ECommerce.Application.Features.Auth.VerifyEmail;
public sealed class VerifyEmailRequestValidator : AbstractValidator<VerifyEmailRequest>
{
    public VerifyEmailRequestValidator() => RuleFor(x => x.Token).NotEmpty().MaximumLength(256);
}
