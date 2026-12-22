using ECommerce.Application.Features.Orders.History;
using ECommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class OrderStatusHistoryRepository : IOrderStatusHistoryRepository
{
    private readonly ApplicationDbContext _db;

    public OrderStatusHistoryRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<OrderStatusHistory>?> FindForOwnerAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var orderExists = await _db.Orders
            .AsNoTracking()
            .AnyAsync(order => order.Id == orderId && order.UserAccountId == userId, cancellationToken);
        if (!orderExists)
        {
            return null;
        }

        return await _db.OrderStatusHistory
            .AsNoTracking()
            .Where(item => item.OrderId == orderId)
            .OrderBy(item => item.Sequence)
            .ToListAsync(cancellationToken);
    }
}
