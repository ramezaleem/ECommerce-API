using FluentValidation;
using ECommerce.Application.Features.Products.List;

namespace ECommerce.Application.Features.Products.Highlights;

public sealed class ProductHighlightsQuery
{
    public int Take { get; set; } = 8;
}

public interface IProductHighlightsRepository
{
    Task<IReadOnlyList<ProductListItem>> GetFeaturedAsync(int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductListItem>> GetNewArrivalsAsync(int take, CancellationToken cancellationToken = default);
}

public interface IProductHighlightsService
{
    Task<IReadOnlyList<ProductListItem>> GetFeaturedAsync(ProductHighlightsQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductListItem>> GetNewArrivalsAsync(ProductHighlightsQuery query, CancellationToken cancellationToken = default);
}

public sealed class ProductHighlightsQueryValidator : AbstractValidator<ProductHighlightsQuery>
{
    public ProductHighlightsQueryValidator() => RuleFor(query => query.Take).InclusiveBetween(1, 50);
}

public sealed class ProductHighlightsService : IProductHighlightsService
{
    private readonly IProductHighlightsRepository _repository;

    public ProductHighlightsService(IProductHighlightsRepository repository) => _repository = repository;

    public Task<IReadOnlyList<ProductListItem>> GetFeaturedAsync(
        ProductHighlightsQuery query,
        CancellationToken cancellationToken = default) =>
        _repository.GetFeaturedAsync(query.Take, cancellationToken);

    public Task<IReadOnlyList<ProductListItem>> GetNewArrivalsAsync(
        ProductHighlightsQuery query,
        CancellationToken cancellationToken = default) =>
        _repository.GetNewArrivalsAsync(query.Take, cancellationToken);
}
