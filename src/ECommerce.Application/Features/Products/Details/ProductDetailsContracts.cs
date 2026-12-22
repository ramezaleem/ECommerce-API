using ECommerce.Application.Features.Products.Admin;

namespace ECommerce.Application.Features.Products.Details;

public sealed record ProductDetailsResponse(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    decimal Price,
    int StockQuantity,
    bool IsInStock,
    Guid CategoryId,
    string CategoryName);

public interface IProductDetailsRepository
{
    Task<ProductDetailsResponse?> FindActiveBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default);
}

public interface IProductDetailsService
{
    Task<ProductDetailsResponse> GetAsync(
        string slug,
        CancellationToken cancellationToken = default);
}

public sealed class ProductDetailsService : IProductDetailsService
{
    private readonly IProductDetailsRepository _repository;

    public ProductDetailsService(IProductDetailsRepository repository) => _repository = repository;

    public async Task<ProductDetailsResponse> GetAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            throw new ProductNotFoundException();
        }

        return await _repository.FindActiveBySlugAsync(
                   slug.Trim().ToLowerInvariant(),
                   cancellationToken)
               ?? throw new ProductNotFoundException();
    }
}
