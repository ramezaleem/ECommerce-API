using System.Data;
using ECommerce.Application.Features.Orders.Create;
using ECommerce.Application.Features.Checkout;
using ECommerce.Application.Pricing;
using ECommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class OrderCreationRepository : IOrderCreationRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IPricingCalculationService _pricing;
    private readonly IOrderChargesCalculationService _charges;
    private readonly OrderChargesPolicy _chargesPolicy;

    public OrderCreationRepository(
        ApplicationDbContext db,
        IPricingCalculationService pricing,
        IOrderChargesCalculationService charges,
        OrderChargesPolicy chargesPolicy)
    {
        _db = db;
        _pricing = pricing;
        _charges = charges;
        _chargesPolicy = chargesPolicy;
    }

    public async Task<Order> CreateAsync(
        Guid userId,
        Guid shippingAddressId,
        DateTimeOffset createdAtUtc,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            throw new OrderCreationException(OrderCreationFailure.InvalidUser);
        }

        if (createdAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Order creation time must be UTC.", nameof(createdAtUtc));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var address = await _db.Addresses
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == shippingAddressId && item.UserAccountId == userId,
                cancellationToken);
        if (address is null)
        {
            throw new OrderCreationException(OrderCreationFailure.AddressNotFound);
        }

        var cart = await _db.ShoppingCarts
            .SingleOrDefaultAsync(item => item.UserAccountId == userId, cancellationToken);
        if (cart is null)
        {
            throw new OrderCreationException(OrderCreationFailure.CartNotFound);
        }

        var cartLines = await (
                from cartItem in _db.ShoppingCartItems.AsNoTracking()
                join product in _db.Products.AsNoTracking() on cartItem.ProductId equals product.Id
                join category in _db.Categories.AsNoTracking() on product.CategoryId equals category.Id
                where cartItem.CartId == cart.Id
                select new CartLine(product.Id, product.Name, product.Price, product.StockQuantity,
                    cartItem.Quantity, product.IsActive && category.IsActive))
            .ToListAsync(cancellationToken);

        if (cartLines.Count == 0)
        {
            throw new OrderCreationException(OrderCreationFailure.EmptyCart);
        }

        if (cartLines.Any(item => !item.IsAvailable))
        {
            throw new OrderCreationException(OrderCreationFailure.ProductUnavailable);
        }

        if (cartLines.Any(item => item.Quantity > item.StockQuantity))
        {
            throw new OrderCreationException(OrderCreationFailure.InsufficientStock);
        }

        var pricing = _pricing.Calculate(cartLines.Select(item => new PricingLineInput(item.UnitPrice, item.Quantity)));
        var charges = _charges.Calculate(pricing.Subtotal, 0m, _chargesPolicy);
        var order = Order.Create(
            userId,
            new OrderShippingAddressSnapshot(
                address.RecipientName,
                address.PhoneNumber,
                address.AddressLine1,
                address.AddressLine2,
                address.City,
                address.StateOrProvince,
                address.PostalCode,
                address.CountryCode),
            cartLines.Select(item => new OrderItemInput(item.ProductId, item.ProductName, item.UnitPrice, item.Quantity)),
            pricing.Subtotal,
            0m,
            charges.Shipping,
            charges.Tax,
            charges.ServiceCharge,
            createdAtUtc);

        foreach (var line in cartLines)
        {
            var updated = await _db.Products
                .Where(product => product.Id == line.ProductId && product.IsActive && product.StockQuantity >= line.Quantity)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(product => product.StockQuantity, product => product.StockQuantity - line.Quantity)
                    .SetProperty(product => product.Version, _ => Guid.NewGuid()), cancellationToken);

            if (updated != 1)
            {
                throw new OrderCreationException(OrderCreationFailure.InsufficientStock);
            }
        }

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);

        await _db.ShoppingCartItems
            .Where(item => item.CartId == cart.Id)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return order;
    }

    private sealed record CartLine(
        Guid ProductId,
        string ProductName,
        decimal UnitPrice,
        int StockQuantity,
        int Quantity,
        bool IsAvailable);
}
