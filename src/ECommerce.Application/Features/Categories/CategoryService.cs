using ECommerce.Domain.Catalog;
namespace ECommerce.Application.Features.Categories;
public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> ListAsync(bool activeOnly, CancellationToken cancellationToken = default);
    Task<Category?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Category?> FindActiveBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(string slug, Guid? exceptId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Category category, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
public sealed class CategoryNotFoundException : Exception { public CategoryNotFoundException() : base("Category was not found.") { } }
public sealed class CategorySlugConflictException : Exception { public CategorySlugConflictException() : base("A category with this slug already exists.") { } }
public interface ICategoryService
{
    Task<IReadOnlyList<CategoryResponse>> ListPublicAsync(CancellationToken cancellationToken = default);
    Task<CategoryResponse> GetPublicAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryResponse>> ListAdminAsync(CancellationToken cancellationToken = default);
    Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default);
    Task<CategoryResponse> UpdateAsync(Guid id, CategoryRequest request, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
}
public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repository;
    public CategoryService(ICategoryRepository repository) => _repository = repository;
    public async Task<IReadOnlyList<CategoryResponse>> ListPublicAsync(CancellationToken ct = default) => (await _repository.ListAsync(true, ct)).Select(Map).ToArray();
    public async Task<CategoryResponse> GetPublicAsync(string slug, CancellationToken ct = default) => Map(await _repository.FindActiveBySlugAsync(slug.ToLowerInvariant(), ct) ?? throw new CategoryNotFoundException());
    public async Task<IReadOnlyList<CategoryResponse>> ListAdminAsync(CancellationToken ct = default) => (await _repository.ListAsync(false, ct)).Select(Map).ToArray();
    public async Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken ct = default)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await _repository.SlugExistsAsync(slug, null, ct)) throw new CategorySlugConflictException();
        var category = Category.Create(request.Name, slug, request.Description, request.DisplayOrder);
        await _repository.AddAsync(category, ct);
        return Map(category);
    }
    public async Task<CategoryResponse> UpdateAsync(Guid id, CategoryRequest request, CancellationToken ct = default)
    {
        var category = await _repository.FindByIdAsync(id, ct) ?? throw new CategoryNotFoundException();
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await _repository.SlugExistsAsync(slug, id, ct)) throw new CategorySlugConflictException();
        category.Update(request.Name, slug, request.Description, request.DisplayOrder);
        try { await _repository.SaveChangesAsync(ct); }
        catch (CategorySlugConflictException) { throw; }
        return Map(category);
    }
    public async Task DeactivateAsync(Guid id, CancellationToken ct = default)
    {
        var category = await _repository.FindByIdAsync(id, ct) ?? throw new CategoryNotFoundException();
        category.Deactivate();
        await _repository.SaveChangesAsync(ct);
    }
    private static CategoryResponse Map(Category category) => new(category.Id, category.Name, category.Slug, category.Description, category.DisplayOrder, category.IsActive);
}
