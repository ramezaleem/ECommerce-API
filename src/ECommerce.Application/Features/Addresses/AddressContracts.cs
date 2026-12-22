using FluentValidation;
namespace ECommerce.Application.Features.Addresses;
public sealed class AddressRequest
{
    public string RecipientName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string? StateOrProvince { get; set; }
    public string PostalCode { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
}
public sealed record AddressResponse(Guid Id, string RecipientName, string PhoneNumber, string AddressLine1, string? AddressLine2, string City, string? StateOrProvince, string PostalCode, string CountryCode);
public sealed class AddressRequestValidator : AbstractValidator<AddressRequest>
{
    public AddressRequestValidator()
    {
        RuleFor(x => x.RecipientName).NotEmpty().MaximumLength(150); RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(200); RuleFor(x => x.AddressLine2).MaximumLength(200);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100); RuleFor(x => x.StateOrProvince).MaximumLength(100);
        RuleFor(x => x.PostalCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.CountryCode).Length(2).Matches("^[A-Z]{2}$").WithMessage("CountryCode must be a two-letter uppercase ISO country code.");
    }
}
