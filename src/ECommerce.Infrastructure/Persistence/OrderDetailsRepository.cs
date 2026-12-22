using ECommerce.Application.Features.Orders.Details;
using ECommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class OrderDetailsRepository : IOrderDetailsRepository
{
    private readonly ApplicationDbContext _db;

    public OrderDetailsRepository(ApplicationDbContext db) => _db = db;

    public Task<Order?> FindForOwnerAsync(
        Guid orderId,
        Guid userId,
        CancellationToken cancellationToken = default) =>
        _db.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .SingleOrDefaultAsync(
                order => order.Id == orderId && order.UserAccountId == userId,
                cancellationToken);
}
