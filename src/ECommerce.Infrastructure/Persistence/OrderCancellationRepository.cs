using System.Data;
using ECommerce.Application.Features.Orders.Cancel;
using ECommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class OrderCancellationRepository : IOrderCancellationRepository
{
    private readonly ApplicationDbContext _db;

    public OrderCancellationRepository(ApplicationDbContext db) => _db = db;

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
            var updated = await _db.Products
                .Where(product => product.Id == item.ProductId && product.StockQuantity <= int.MaxValue - item.Quantity)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(product => product.StockQuantity, product => product.StockQuantity + item.Quantity)
                    .SetProperty(product => product.Version, _ => Guid.NewGuid()), cancellationToken);

            if (updated != 1)
            {
                throw new OrderCancellationException(OrderCancellationFailure.InventoryRestoreConflict);
            }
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
