using System.Data;
using ECommerce.Application.Features.Cart;
using ECommerce.Domain.Catalog;
using ECommerce.Domain.Shopping;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Shopping;

public sealed class CartCommandRepository : ICartCommandRepository
{
    private readonly ApplicationDbContext _db;

    public CartCommandRepository(ApplicationDbContext db) => _db = db;

    public async Task<CartCommandStatus> AddItemAsync(
        Guid userId,
        Guid productId,
        int quantity,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (quantity is < 1 or > 99)
        {
            return CartCommandStatus.QuantityLimitExceeded;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var cart = await FindOrCreateCartAsync(userId, nowUtc, cancellationToken);
        var product = await FindProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return CartCommandStatus.ProductNotFound;
        }

        if (!product.IsAvailable)
        {
            return CartCommandStatus.ProductUnavailable;
        }

        var item = await _db.ShoppingCartItems.SingleOrDefaultAsync(
            cartItem => cartItem.CartId == cart.Id && cartItem.ProductId == product.Product.Id,
            cancellationToken);
        var resultingQuantity = (item?.Quantity ?? 0) + quantity;
        if (resultingQuantity > 99)
        {
            return CartCommandStatus.QuantityLimitExceeded;
        }

        if (resultingQuantity > product.Product.StockQuantity)
        {
            return CartCommandStatus.InsufficientStock;
        }

        if (item is null)
        {
            _db.ShoppingCartItems.Add(ShoppingCartItem.Create(cart.Id, productId, quantity));
        }
        else
        {
            item.SetQuantity(resultingQuantity);
        }

        cart.Touch(nowUtc);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CartCommandStatus.Success;
    }

    public async Task<CartCommandStatus> UpdateItemAsync(
        Guid userId,
        Guid cartItemId,
        int quantity,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        if (quantity is < 1 or > 99)
        {
            return CartCommandStatus.QuantityLimitExceeded;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var cart = await FindCartAsync(userId, cancellationToken);
        if (cart is null)
        {
            return CartCommandStatus.CartItemNotFound;
        }

        var item = await _db.ShoppingCartItems.SingleOrDefaultAsync(
            cartItem => cartItem.Id == cartItemId && cartItem.CartId == cart.Id,
            cancellationToken);
        if (item is null)
        {
            return CartCommandStatus.CartItemNotFound;
        }

        var product = await FindProductAsync(item.ProductId, cancellationToken);
        if (product is null)
        {
            return CartCommandStatus.ProductNotFound;
        }

        if (!product.IsAvailable)
        {
            return CartCommandStatus.ProductUnavailable;
        }

        if (quantity > product.Product.StockQuantity)
        {
            return CartCommandStatus.InsufficientStock;
        }

        item.SetQuantity(quantity);
        cart.Touch(nowUtc);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CartCommandStatus.Success;
    }

    public async Task<CartCommandStatus> RemoveItemAsync(
        Guid userId,
        Guid cartItemId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var cart = await FindCartAsync(userId, cancellationToken);
        if (cart is null)
        {
            return CartCommandStatus.CartItemNotFound;
        }

        var item = await _db.ShoppingCartItems.SingleOrDefaultAsync(
            cartItem => cartItem.Id == cartItemId && cartItem.CartId == cart.Id,
            cancellationToken);
        if (item is null)
        {
            return CartCommandStatus.CartItemNotFound;
        }

        _db.ShoppingCartItems.Remove(item);
        cart.Touch(nowUtc);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CartCommandStatus.Success;
    }

    public async Task ClearAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var cart = await FindCartAsync(userId, cancellationToken);
        if (cart is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var items = await _db.ShoppingCartItems
            .Where(cartItem => cartItem.CartId == cart.Id)
            .ToListAsync(cancellationToken);
        if (items.Count > 0)
        {
            _db.ShoppingCartItems.RemoveRange(items);
            cart.Touch(nowUtc);
            await _db.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private Task<ShoppingCart?> FindCartAsync(Guid userId, CancellationToken cancellationToken) =>
        _db.ShoppingCarts.SingleOrDefaultAsync(cart => cart.UserAccountId == userId, cancellationToken);

    private async Task<ShoppingCart> FindOrCreateCartAsync(
        Guid userId,
        DateTimeOffset nowUtc,
        CancellationToken cancellationToken)
    {
        var cart = await FindCartAsync(userId, cancellationToken);
        if (cart is not null)
        {
            return cart;
        }

        cart = ShoppingCart.Create(userId, nowUtc);
        _db.ShoppingCarts.Add(cart);
        return cart;
    }

    private async Task<ProductAvailability?> FindProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        var result = await (
                from product in _db.Products
                join category in _db.Categories
                    on product.CategoryId equals category.Id
                where product.Id == productId
                select new ProductAvailability(product, product.IsActive && category.IsActive))
            .SingleOrDefaultAsync(cancellationToken);

        return result;
    }

    private sealed record ProductAvailability(Product Product, bool IsAvailable);
}
