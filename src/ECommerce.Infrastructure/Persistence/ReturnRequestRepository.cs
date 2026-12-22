using System.Data;
using ECommerce.Application.Features.Returns.Create;
using ECommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class ReturnRequestRepository : IReturnRequestRepository
{
    private readonly ApplicationDbContext _db;
    public ReturnRequestRepository(ApplicationDbContext db) => _db = db;

    public async Task<ReturnRequest> CreateAsync(Guid userId, Guid orderId, CreateReturnRequestRequest request, DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var order = await _db.Orders.AsNoTracking().Include(item => item.Items)
            .SingleOrDefaultAsync(item => item.Id == orderId && item.UserAccountId == userId, cancellationToken);
        if (order is null)
            throw new ReturnRequestException(ReturnRequestFailure.OrderNotFound);
        if (order.Status != OrderStatus.Delivered)
            throw new ReturnRequestException(ReturnRequestFailure.OrderNotEligible);

        var requestedIds = request.Items.Select(item => item.OrderItemId).Distinct().ToArray();
        var orderItems = order.Items.Where(item => requestedIds.Contains(item.Id)).ToDictionary(item => item.Id);
        if (orderItems.Count != requestedIds.Length)
            throw new ReturnRequestException(ReturnRequestFailure.OrderItemNotFound);

        var previouslyRequested = await (
            from returnRequest in _db.ReturnRequests.AsNoTracking()
            join returnItem in _db.ReturnRequestItems.AsNoTracking() on returnRequest.Id equals returnItem.ReturnRequestId
            where returnRequest.OrderId == orderId && returnRequest.Status != ReturnRequestStatus.Rejected && requestedIds.Contains(returnItem.OrderItemId)
            group returnItem by returnItem.OrderItemId into grouped
            select new { OrderItemId = grouped.Key, Quantity = grouped.Sum(item => item.Quantity) })
            .ToDictionaryAsync(item => item.OrderItemId, item => item.Quantity, cancellationToken);

        var inputs = new List<ReturnRequestItemInput>(request.Items.Count);
        foreach (var requested in request.Items)
        {
            var orderItem = orderItems[requested.OrderItemId];
            var priorQuantity = previouslyRequested.GetValueOrDefault(orderItem.Id);
            if (!ReturnQuantityRules.CanRequest(orderItem.Quantity, priorQuantity, requested.Quantity))
                throw new ReturnRequestException(ReturnRequestFailure.ReturnQuantityUnavailable);
            inputs.Add(new ReturnRequestItemInput(order.Id, orderItem.Id, orderItem.ProductId, orderItem.ProductName, requested.Quantity, orderItem.UnitPrice));
        }

        var newReturnRequest = ReturnRequest.Create(orderId, userId, request.Reason, inputs, createdAtUtc);
        _db.ReturnRequests.Add(newReturnRequest);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return newReturnRequest;
    }
}
