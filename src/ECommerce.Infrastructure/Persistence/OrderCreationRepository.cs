using System.Data;
using ECommerce.Application.Abstractions.Inventory;
using ECommerce.Application.Features.Orders.Create;
using ECommerce.Application.Features.Checkout;
using ECommerce.Application.Pricing;
using ECommerce.Application.Coupons;
using ECommerce.Domain.Coupons;
using ECommerce.Domain.Orders;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class OrderCreationRepository : IOrderCreationRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IPricingCalculationService _pricing;
    private readonly IOrderChargesCalculationService _charges;
    private readonly OrderChargesPolicy _chargesPolicy;
    private readonly IInventoryService _inventory;
    private readonly ICouponValidationService _couponValidation;
    private readonly IDiscountCalculationService _discounts;

    public OrderCreationRepository(
        ApplicationDbContext db,
        IPricingCalculationService pricing,
        IOrderChargesCalculationService charges,
        OrderChargesPolicy chargesPolicy,
        IInventoryService inventory,
        ICouponValidationService couponValidation,
        IDiscountCalculationService discounts)
    {
        _db = db;
        _pricing = pricing;
        _charges = charges;
        _chargesPolicy = chargesPolicy;
        _inventory = inventory;
        _couponValidation = couponValidation;
        _discounts = discounts;
    }

    public async Task<Order> CreateAsync(
        Guid userId,
        Guid shippingAddressId,
        string? couponCode,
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
        Coupon? coupon = null;
        var discountAmount = 0m;
        if (!string.IsNullOrWhiteSpace(couponCode))
        {
            var normalizedCode = couponCode.Trim().ToUpperInvariant();
            coupon = await _db.Coupons.SingleOrDefaultAsync(item => item.Code == normalizedCode, cancellationToken);
            if (coupon is null)
                throw new OrderCreationException(OrderCreationFailure.CouponNotFound);

            var validation = _couponValidation.Validate(
                new CouponDefinition(coupon.Code, coupon.IsActive, coupon.ValidFromUtc, coupon.ValidUntilUtc,
                    coupon.MinimumOrderSubtotal, coupon.MaximumRedemptions, coupon.RedemptionCount),
                new CouponValidationContext(normalizedCode, pricing.Subtotal, createdAtUtc));
            if (!validation.IsValid)
                throw new OrderCreationException(OrderCreationFailure.CouponInvalid);

            var discountType = coupon.DiscountKind == CouponDiscountKind.Percentage
                ? DiscountType.Percentage
                : DiscountType.FixedAmount;
            discountAmount = _discounts.Calculate(pricing.Subtotal, discountType, coupon.DiscountValue).DiscountAmount;
        }

        var charges = _charges.Calculate(pricing.Subtotal, discountAmount, _chargesPolicy);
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
            discountAmount,
            charges.Shipping,
            charges.Tax,
            charges.ServiceCharge,
            createdAtUtc);

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);

        foreach (var line in cartLines)
        {
            InventoryOperationResult inventoryResult;
            try
            {
                inventoryResult = await _inventory.ReserveAsync(
                    new InventoryAdjustment(order.Id, line.ProductId, line.Quantity, userId),
                    cancellationToken);
            }
            catch (SqlException exception) when (exception.Number == 1205)
            {
                throw new OrderCreationException(OrderCreationFailure.ConcurrencyConflict);
            }
            catch (DbUpdateException exception) when (exception.GetBaseException() is SqlException { Number: 1205 })
            {
                throw new OrderCreationException(OrderCreationFailure.ConcurrencyConflict);
            }
            if (inventoryResult == InventoryOperationResult.InsufficientStock)
            {
                throw new OrderCreationException(OrderCreationFailure.InsufficientStock);
            }

            if (inventoryResult != InventoryOperationResult.Success)
            {
                throw new OrderCreationException(OrderCreationFailure.ProductUnavailable);
            }
        }

        if (coupon is not null)
        {
            var updated = await _db.Coupons
                .Where(item => item.Id == coupon.Id && item.IsActive &&
                    (item.ValidFromUtc == null || item.ValidFromUtc <= createdAtUtc) &&
                    (item.ValidUntilUtc == null || item.ValidUntilUtc >= createdAtUtc) &&
                    (item.MaximumRedemptions == null || item.RedemptionCount < item.MaximumRedemptions))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(item => item.RedemptionCount, item => item.RedemptionCount + 1)
                    .SetProperty(item => item.Version, _ => Guid.NewGuid()), cancellationToken);
            if (updated != 1)
                throw new OrderCreationException(OrderCreationFailure.CouponInvalid);

            _db.CouponUsages.Add(CouponUsage.Reserve(
                coupon.Id, order.Id, userId, coupon.Code, discountAmount, createdAtUtc));
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsDuplicateCouponUsage(exception))
            {
                throw new OrderCreationException(OrderCreationFailure.CouponAlreadyUsed);
            }
        }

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

    private static bool IsDuplicateCouponUsage(DbUpdateException exception) =>
        exception.InnerException is Microsoft.Data.SqlClient.SqlException sqlException &&
        sqlException.Number is 2601 or 2627 &&
        sqlException.Message.Contains("UX_CouponUsages_OrderId", StringComparison.OrdinalIgnoreCase);
}
