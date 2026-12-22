using FluentValidation;
namespace ECommerce.Application.Features.Categories;
public sealed class CategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
}
public sealed record CategoryResponse(Guid Id, string Name, string Slug, string? Description, int DisplayOrder, bool IsActive);
public sealed class CategoryRequestValidator : AbstractValidator<CategoryRequest>
{
    public CategoryRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MaximumLength(100);
        RuleFor(request => request.Slug).NotEmpty().MaximumLength(120).Matches("^[a-z0-9]+(?:-[a-z0-9]+)*$").WithMessage("Slug must use lowercase letters, numbers, and single hyphens.");
        RuleFor(request => request.Description).MaximumLength(500);
        RuleFor(request => request.DisplayOrder).GreaterThanOrEqualTo(0);
    }
}
