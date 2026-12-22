using System.Data;
using ECommerce.Application.Abstractions.Inventory;
using ECommerce.Application.Features.Orders.Cancel;
using ECommerce.Domain.Orders;
using ECommerce.Domain.Coupons;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class OrderCancellationRepository : IOrderCancellationRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IInventoryService _inventory;

    public OrderCancellationRepository(ApplicationDbContext db, IInventoryService inventory)
    {
        _db = db;
        _inventory = inventory;
    }

    public async Task<Order> CancelAsync(
        Guid orderId,
        Guid userId,
        DateTimeOffset cancelledAtUtc,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var order = await _db.Orders
            .Include(item => item.Items)
            .SingleOrDefaultAsync(
                item => item.Id == orderId && item.UserAccountId == userId,
                cancellationToken);
        if (order is null)
        {
            throw new OrderCancellationException(OrderCancellationFailure.OrderNotFound);
        }

        if (order.Status != OrderStatus.PendingPayment)
        {
            throw new OrderCancellationException(OrderCancellationFailure.OrderCannotBeCancelled);
        }

        foreach (var item in order.Items)
        {
            var inventoryResult = await _inventory.ReleaseAsync(
                new InventoryAdjustment(order.Id, item.ProductId, item.Quantity, userId),
                cancellationToken);
            if (inventoryResult != InventoryOperationResult.Success)
            {
                throw new OrderCancellationException(OrderCancellationFailure.InventoryRestoreConflict);
            }
        }

        var couponUsage = await _db.CouponUsages.SingleOrDefaultAsync(
            usage => usage.OrderId == order.Id && usage.Status == CouponUsageStatus.Reserved,
            cancellationToken);
        if (couponUsage is not null)
        {
            var released = await _db.Coupons
                .Where(coupon => coupon.Id == couponUsage.CouponId && coupon.RedemptionCount > 0)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(coupon => coupon.RedemptionCount, coupon => coupon.RedemptionCount - 1)
                    .SetProperty(coupon => coupon.Version, _ => Guid.NewGuid()), cancellationToken);
            if (released != 1)
                throw new OrderCancellationException(OrderCancellationFailure.CouponReleaseConflict);
            couponUsage.Release(cancelledAtUtc);
        }

        order.Cancel(cancelledAtUtc);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new OrderCancellationException(OrderCancellationFailure.OrderCannotBeCancelled);
        }

        await transaction.CommitAsync(cancellationToken);
        return order;
    }
}
