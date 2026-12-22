using FluentValidation;

namespace ECommerce.Application.Features.Products.Admin;

public class ProductAdminFields
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public Guid CategoryId { get; set; }
    public bool IsFeatured { get; set; }
}

public sealed class CreateProductAdminRequest : ProductAdminFields { }
public sealed class UpdateProductAdminRequest : ProductAdminFields { public Guid Version { get; set; } }

public sealed record ProductAdminResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    decimal Price,
    int StockQuantity,
    Guid CategoryId,
    bool IsFeatured,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    Guid Version);

public class ProductAdminFieldsValidator<T> : AbstractValidator<T> where T : ProductAdminFields
{
    public ProductAdminFieldsValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(150);
        RuleFor(request => request.Slug).NotEmpty().MaximumLength(160).Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$");
        RuleFor(request => request.Description).MaximumLength(2000);
        RuleFor(request => request.Price)
            .InclusiveBetween(0.01m, 999_999_999m)
            .Must(price => decimal.Round(price, 2) == price)
            .WithMessage("Price must have no more than two decimal places.");
        RuleFor(request => request.StockQuantity).GreaterThanOrEqualTo(0);
        RuleFor(request => request.CategoryId).NotEmpty();
    }
}

public sealed class UpdateProductAdminRequestValidator : ProductAdminFieldsValidator<UpdateProductAdminRequest>
{
    public UpdateProductAdminRequestValidator() => RuleFor(request => request.Version).NotEmpty();
}

public sealed class CreateProductAdminRequestValidator : ProductAdminFieldsValidator<CreateProductAdminRequest> { }
