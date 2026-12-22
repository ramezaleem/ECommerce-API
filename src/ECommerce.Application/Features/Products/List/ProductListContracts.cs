using FluentValidation;

namespace ECommerce.Application.Features.Products.List;

public sealed class ProductListQuery
{
    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public decimal? MinimumPrice { get; set; }
    public decimal? MaximumPrice { get; set; }
    public bool? InStock { get; set; }
    public string SortBy { get; set; } = "name";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed record ProductListItem(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    decimal Price,
    int StockQuantity,
    Guid CategoryId,
    string CategoryName);

public sealed record ProductListResponse(
    IReadOnlyList<ProductListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public interface IProductListRepository
{
    Task<(IReadOnlyList<ProductListItem> Items, int TotalCount)> SearchAsync(
        ProductListQuery query,
        CancellationToken cancellationToken = default);
}

public interface IProductListService
{
    Task<ProductListResponse> SearchAsync(
        ProductListQuery query,
        CancellationToken cancellationToken = default);
}

public sealed class ProductListService : IProductListService
{
    private readonly IProductListRepository _repository;

    public ProductListService(IProductListRepository repository) => _repository = repository;

    public async Task<ProductListResponse> SearchAsync(
        ProductListQuery query,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _repository.SearchAsync(query, cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)query.PageSize);

        return new ProductListResponse(items, query.Page, query.PageSize, totalCount, totalPages);
    }
}

public sealed class ProductListQueryValidator : AbstractValidator<ProductListQuery>
{
    private static readonly string[] SupportedSortOptions = { "name", "name-desc", "price-asc", "price-desc", "stock-desc", "relevance" };

    public ProductListQueryValidator()
    {
        RuleFor(query => query.Search).MaximumLength(100);
        RuleFor(query => query.MinimumPrice).GreaterThanOrEqualTo(0).When(query => query.MinimumPrice.HasValue);
        RuleFor(query => query.MaximumPrice).GreaterThanOrEqualTo(0).When(query => query.MaximumPrice.HasValue);
        RuleFor(query => query).Must(query =>
                !query.MinimumPrice.HasValue || !query.MaximumPrice.HasValue || query.MinimumPrice <= query.MaximumPrice)
            .WithName("PriceRange")
            .WithMessage("MinimumPrice cannot exceed MaximumPrice.");
        RuleFor(query => query.SortBy)
            .Must(sortBy => SupportedSortOptions.Contains(sortBy, StringComparer.OrdinalIgnoreCase))
            .WithMessage("SortBy must be name, name-desc, price-asc, price-desc, stock-desc, or relevance.");
        RuleFor(query => query.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}
