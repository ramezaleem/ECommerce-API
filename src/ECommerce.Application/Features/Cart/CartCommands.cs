namespace ECommerce.Application.Features.Cart;

public enum CartCommandStatus
{
    Success,
    ProductNotFound,
    ProductUnavailable,
    InsufficientStock,
    QuantityLimitExceeded,
    CartItemNotFound
}

public interface ICartCommandRepository
{
    Task<CartCommandStatus> AddItemAsync(Guid userId, Guid productId, int quantity, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
    Task<CartCommandStatus> UpdateItemAsync(Guid userId, Guid cartItemId, int quantity, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
    Task<CartCommandStatus> RemoveItemAsync(Guid userId, Guid cartItemId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
    Task ClearAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default);
}

public sealed class CartProductNotFoundException : Exception { public CartProductNotFoundException() : base("Product was not found.") { } }
public sealed class CartProductUnavailableException : Exception { public CartProductUnavailableException() : base("Product is inactive or its category is inactive.") { } }
public sealed class CartStockConflictException : Exception { public CartStockConflictException() : base("Requested quantity exceeds current stock.") { } }
public sealed class CartQuantityLimitException : Exception { public CartQuantityLimitException() : base("Cart item quantity cannot exceed 99.") { } }
public sealed class CartItemNotFoundException : Exception { public CartItemNotFoundException() : base("Cart item was not found for this user.") { } }

public static class CartCommandStatusExtensions
{
    public static void ThrowIfFailed(this CartCommandStatus status)
    {
        switch (status)
        {
            case CartCommandStatus.Success:
                return;
            case CartCommandStatus.ProductNotFound:
                throw new CartProductNotFoundException();
            case CartCommandStatus.ProductUnavailable:
                throw new CartProductUnavailableException();
            case CartCommandStatus.InsufficientStock:
                throw new CartStockConflictException();
            case CartCommandStatus.QuantityLimitExceeded:
                throw new CartQuantityLimitException();
            case CartCommandStatus.CartItemNotFound:
                throw new CartItemNotFoundException();
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown cart command status.");
        }
    }
}
