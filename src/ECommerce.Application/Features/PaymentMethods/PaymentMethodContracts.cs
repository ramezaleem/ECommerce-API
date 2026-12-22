using FluentValidation;

namespace ECommerce.Application.Features.PaymentMethods;

public sealed class SavePaymentMethodRequest
{
    public string Provider { get; set; } = string.Empty;
    public string ProviderMethodReference { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Last4 { get; set; } = string.Empty;
    public int ExpiryMonth { get; set; }
    public int ExpiryYear { get; set; }
}

public sealed record SavedPaymentMethodResponse(
    Guid Id,
    string Provider,
    string Brand,
    string Last4,
    int ExpiryMonth,
    int ExpiryYear,
    DateTimeOffset CreatedAtUtc);

public sealed class SavePaymentMethodRequestValidator : AbstractValidator<SavePaymentMethodRequest>
{
    public SavePaymentMethodRequestValidator()
    {
        RuleFor(request => request.Provider).NotEmpty().MaximumLength(40);
        RuleFor(request => request.ProviderMethodReference).NotEmpty().MaximumLength(256);
        RuleFor(request => request.Brand).NotEmpty().MaximumLength(40);
        RuleFor(request => request.Last4).Length(4).Matches("^[0-9]{4}$");
        RuleFor(request => request.ExpiryMonth).InclusiveBetween(1, 12);
        RuleFor(request => request.ExpiryYear).InclusiveBetween(2000, 2200);
    }
}
