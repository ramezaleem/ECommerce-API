using FluentValidation;
namespace ECommerce.Application.Features.Profile;
public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(100).Must(x => x == x.Trim()).WithMessage("Display name cannot start or end with whitespace.");
        RuleFor(x => x.PhoneNumber).MaximumLength(32).When(x => x.PhoneNumber is not null);
    }
}
