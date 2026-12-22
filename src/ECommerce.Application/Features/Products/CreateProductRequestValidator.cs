using ECommerce.Application.DTOs.Products;
using FluentValidation;

namespace ECommerce.Application.Features.Products;

/// <summary>
/// Product creation rules reflect the current request contract: bounded name and price, nonnegative stock.
/// </summary>
public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(request => request.Price)
            .InclusiveBetween(0.01m, 999_999_999m);

        RuleFor(request => request.StockQuantity)
            .GreaterThanOrEqualTo(0);
    }
}
