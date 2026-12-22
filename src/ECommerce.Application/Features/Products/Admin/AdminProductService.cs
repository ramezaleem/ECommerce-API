using ECommerce.Application.Features.Categories;
using ECommerce.Domain.Catalog;

namespace ECommerce.Application.Features.Products.Admin;

public interface IAdminProductRepository
{
    Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default);
    Task<Product?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Product product, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public sealed class ProductNotFoundException : Exception
{
    public ProductNotFoundException() : base("Product was not found.") { }
}

public sealed class ProductSlugConflictException : Exception
{
    public ProductSlugConflictException() : base("A product with this slug already exists.") { }
}

public sealed class ProductCategoryNotAvailableException : Exception
{
    public ProductCategoryNotAvailableException() : base("An active category is required for the product.") { }
}

public interface IAdminProductService
{
    Task<IReadOnlyList<ProductAdminResponse>> ListAsync(CancellationToken cancellationToken = default);
    Task<ProductAdminResponse> CreateAsync(CreateProductAdminRequest request, CancellationToken cancellationToken = default);
    Task<ProductAdminResponse> UpdateAsync(Guid id, UpdateProductAdminRequest request, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, Guid version, CancellationToken cancellationToken = default);
}

public sealed class AdminProductService : IAdminProductService
{
    private readonly IAdminProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly TimeProvider _clock;

    public AdminProductService(
        IAdminProductRepository products,
        ICategoryRepository categories,
        TimeProvider clock)
    {
        _products = products;
        _categories = categories;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ProductAdminResponse>> ListAsync(CancellationToken cancellationToken = default) =>
        (await _products.ListAsync(cancellationToken)).Select(Map).ToArray();

    public async Task<ProductAdminResponse> CreateAsync(
        CreateProductAdminRequest request,
        CancellationToken cancellationToken = default)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await _products.SlugExistsAsync(slug, null, cancellationToken))
        {
            throw new ProductSlugConflictException();
        }

        await EnsureActiveCategory(request.CategoryId, cancellationToken);
        var product = Product.Create(
            request.Name,
            slug,
            request.Description,
            request.Price,
            request.StockQuantity,
            request.CategoryId,
            request.IsFeatured,
            _clock.GetUtcNow());
        await _products.AddAsync(product, cancellationToken);
        return Map(product);
    }

    public async Task<ProductAdminResponse> UpdateAsync(
        Guid id,
        UpdateProductAdminRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await _products.FindByIdAsync(id, cancellationToken)
            ?? throw new ProductNotFoundException();
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await _products.SlugExistsAsync(slug, id, cancellationToken))
        {
            throw new ProductSlugConflictException();
        }

        await EnsureActiveCategory(request.CategoryId, cancellationToken);
        product.Update(
            request.Version,
            request.Name,
            slug,
            request.Description,
            request.Price,
            request.StockQuantity,
            request.CategoryId,
            request.IsFeatured);
        await _products.SaveChangesAsync(cancellationToken);
        return Map(product);
    }

    public async Task DeactivateAsync(Guid id, Guid version, CancellationToken cancellationToken = default)
    {
        var product = await _products.FindByIdAsync(id, cancellationToken)
            ?? throw new ProductNotFoundException();
        product.Deactivate(version);
        await _products.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureActiveCategory(Guid id, CancellationToken cancellationToken)
    {
        var category = await _categories.FindByIdAsync(id, cancellationToken);
        if (category is null || !category.IsActive)
        {
            throw new ProductCategoryNotAvailableException();
        }
    }

    private static ProductAdminResponse Map(Product product) => new(
        product.Id,
        product.Name,
        product.Slug,
        product.Description,
        product.Price,
        product.StockQuantity,
        product.CategoryId,
        product.IsFeatured,
        product.IsActive,
        product.CreatedAtUtc,
        product.Version);
}
