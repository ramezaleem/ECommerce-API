using System.Data;
using ECommerce.Application.Features.Orders.AdminStatus;
using ECommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class AdminOrderStatusRepository : IAdminOrderStatusRepository
{
    private readonly ApplicationDbContext _db;

    public AdminOrderStatusRepository(ApplicationDbContext db) => _db = db;

    public async Task<Order> AdvanceAsync(
        Guid orderId,
        Guid actorUserId,
        OrderStatus targetStatus,
        DateTimeOffset updatedAtUtc,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var order = await _db.Orders
            .Include(item => item.StatusHistory)
            .SingleOrDefaultAsync(item => item.Id == orderId, cancellationToken);
        if (order is null)
        {
            throw new AdminOrderStatusException(AdminOrderStatusFailure.OrderNotFound);
        }

        try
        {
            order.AdvanceFulfillmentStatus(targetStatus, actorUserId, updatedAtUtc);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOrderStateTransitionException)
        {
            throw new AdminOrderStatusException(AdminOrderStatusFailure.TransitionNotAllowed);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AdminOrderStatusException(AdminOrderStatusFailure.ConcurrencyConflict);
        }

        await transaction.CommitAsync(cancellationToken);
        return order;
    }
}
