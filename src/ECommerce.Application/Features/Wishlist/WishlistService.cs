using ECommerce.Domain.Customers;

namespace ECommerce.Application.Features.Wishlist;

public sealed record WishlistItemResponse(Guid ProductId, string Name, string Slug, decimal Price, bool IsInStock, DateTimeOffset AddedAtUtc);

public interface IWishlistRepository
{
    Task<IReadOnlyList<WishlistItemResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ProductExistsAndActiveAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<bool> AddAsync(WishlistItem item, CancellationToken cancellationToken = default);
    Task<bool> RemoveAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default);
}

public sealed class WishlistProductNotFoundException : Exception
{
    public WishlistProductNotFoundException() : base("Active product was not found.") { }
}

public sealed class WishlistItemNotFoundException : Exception
{
    public WishlistItemNotFoundException() : base("Wishlist item was not found for this user.") { }
}

public sealed class WishlistService
{
    private readonly IWishlistRepository _repository;
    private readonly TimeProvider _clock;

    public WishlistService(IWishlistRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public Task<IReadOnlyList<WishlistItemResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _repository.ListAsync(userId, cancellationToken);

    public async Task<bool> AddAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default)
    {
        if (!await _repository.ProductExistsAndActiveAsync(productId, cancellationToken))
        {
            throw new WishlistProductNotFoundException();
        }

        return await _repository.AddAsync(WishlistItem.Create(userId, productId, _clock.GetUtcNow()), cancellationToken);
    }

    public async Task RemoveAsync(Guid userId, Guid productId, CancellationToken cancellationToken = default)
    {
        if (!await _repository.RemoveAsync(userId, productId, cancellationToken))
        {
            throw new WishlistItemNotFoundException();
        }
    }
}
