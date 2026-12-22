using ECommerce.Application.Features.Orders.List;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class OrderListRepository : IOrderListRepository
{
    private readonly ApplicationDbContext _db;

    public OrderListRepository(ApplicationDbContext db) => _db = db;

    public async Task<(int TotalCount, IReadOnlyList<MyOrderSummary> Items)> ListForUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        var orders = _db.Orders
            .AsNoTracking()
            .Where(order => order.UserAccountId == userId);
        var totalCount = await orders.CountAsync(cancellationToken);

        var items = await orders
            .OrderByDescending(order => order.CreatedAtUtc)
            .ThenByDescending(order => order.Id)
            .Skip(skip)
            .Take(take)
            .Select(order => new MyOrderSummary(
                order.Id,
                order.Status,
                order.CreatedAtUtc,
                order.Total,
                order.Items.Count))
            .ToListAsync(cancellationToken);

        return (totalCount, items);
    }
}
