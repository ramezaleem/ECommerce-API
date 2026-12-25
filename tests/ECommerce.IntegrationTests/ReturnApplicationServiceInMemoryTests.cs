using ECommerce.Application.Abstractions.Inventory;
using ECommerce.Application.Abstractions.Logging;
using ECommerce.Application.Features.Returns.Admin;
using ECommerce.Application.Features.Returns.Create;
using ECommerce.Domain.Orders;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ECommerce.IntegrationTests;

public sealed class ReturnApplicationServiceInMemoryTests
{
    private static readonly DateTimeOffset Now = new(2032, 5, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Create_return_request_persists_owned_delivered_order_item_snapshot()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var order = CreateOrder(userId, OrderStatus.Delivered);
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var orderItem = Assert.Single(order.Items);

        var response = await CreateService(db).CreateAsync(userId, order.Id,
            Request(orderItem.Id, 1, "Damaged"));

        var persisted = await db.ReturnRequests.Include(item => item.Items).SingleAsync();
        var returnedItem = Assert.Single(persisted.Items);
        Assert.Equal(order.Id, response.OrderId);
        Assert.Equal(ReturnRequestStatus.Pending, response.Status);
        Assert.Equal(orderItem.ProductId, returnedItem.ProductId);
        Assert.Equal(orderItem.ProductName, returnedItem.ProductName);
        Assert.Equal(orderItem.UnitPrice, returnedItem.UnitPrice);
        Assert.Equal(1, returnedItem.Quantity);
    }

    [Fact]
    public async Task Create_return_request_rejects_invalid_input_before_repository_call()
    {
        var repository = new RecordingReturnRepository();
        var service = new CreateReturnRequestService(repository, new FixedTimeProvider());

        var exception = await Assert.ThrowsAsync<ReturnRequestException>(() =>
            service.CreateAsync(Guid.NewGuid(), Guid.NewGuid(), Request(Guid.Empty, 0, " ")));

        Assert.Equal(ReturnRequestFailure.InvalidRequest, exception.Failure);
        Assert.Equal(0, repository.Calls);
    }

    [Fact]
    public async Task Create_return_request_hides_missing_and_foreign_orders()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var order = CreateOrder(ownerId, OrderStatus.Delivered);
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var itemId = Assert.Single(order.Items).Id;
        var service = CreateService(db);

        var missing = await Assert.ThrowsAsync<ReturnRequestException>(() =>
            service.CreateAsync(ownerId, Guid.NewGuid(), Request(itemId, 1, "Reason")));
        var foreign = await Assert.ThrowsAsync<ReturnRequestException>(() =>
            service.CreateAsync(Guid.NewGuid(), order.Id, Request(itemId, 1, "Reason")));

        Assert.Equal(ReturnRequestFailure.OrderNotFound, missing.Failure);
        Assert.Equal(ReturnRequestFailure.OrderNotFound, foreign.Failure);
        Assert.Empty(db.ReturnRequests);
    }

    [Fact]
    public async Task Create_return_request_rejects_undelivered_order_and_unowned_item()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var order = CreateOrder(userId, OrderStatus.Confirmed);
        var deliveredOrder = CreateOrder(userId, OrderStatus.Delivered);
        db.Orders.AddRange(order, deliveredOrder);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var notDelivered = await Assert.ThrowsAsync<ReturnRequestException>(() =>
            service.CreateAsync(userId, order.Id, Request(Assert.Single(order.Items).Id, 1, "Reason")));
        var wrongItem = await Assert.ThrowsAsync<ReturnRequestException>(() =>
            service.CreateAsync(userId, deliveredOrder.Id, Request(Guid.NewGuid(), 1, "Reason")));

        Assert.Equal(ReturnRequestFailure.OrderNotEligible, notDelivered.Failure);
        Assert.Equal(ReturnRequestFailure.OrderItemNotFound, wrongItem.Failure);
        Assert.Empty(db.ReturnRequests);
    }

    [Fact]
    public async Task Create_return_request_rejects_quantity_already_returned_or_over_purchased()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var order = CreateOrder(userId, OrderStatus.Delivered);
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var orderItem = Assert.Single(order.Items);
        db.ReturnRequests.Add(ReturnRequest.Create(order.Id, userId, "Prior return",
            [new ReturnRequestItemInput(order.Id, orderItem.Id, orderItem.ProductId, orderItem.ProductName, 1, orderItem.UnitPrice)], Now));
        await db.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<ReturnRequestException>(() =>
            CreateService(db).CreateAsync(userId, order.Id, Request(orderItem.Id, 2, "Too many")));

        Assert.Equal(ReturnRequestFailure.ReturnQuantityUnavailable, exception.Failure);
        Assert.Single(db.ReturnRequests);
    }

    [Fact]
    public async Task Admin_can_approve_return_restore_inventory_and_log_transition()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var order = CreateOrder(userId, OrderStatus.Delivered);
        var orderItem = Assert.Single(order.Items);
        db.Orders.Add(order);
        var returnRequest = CreateReturn(order, orderItem, userId, 1);
        db.ReturnRequests.Add(returnRequest);
        await db.SaveChangesAsync();
        var inventory = new RecordingInventoryService();
        var logger = new RecordingTransitionLogger();
        var adminId = Guid.NewGuid();

        var response = await CreateAdminService(db, inventory, logger).DecideAsync(returnRequest.Id, adminId,
            new AdminReturnDecisionRequest(returnRequest.Version, ReturnRequestStatus.Approved, "Accepted"));

        Assert.Equal(ReturnRequestStatus.Approved, response.Status);
        Assert.Equal(adminId, response.DecidedByUserId);
        var adjustment = Assert.Single(inventory.Restores);
        Assert.Equal(order.Id, adjustment.OrderId);
        Assert.Equal(orderItem.ProductId, adjustment.ProductId);
        Assert.Equal(1, adjustment.Quantity);
        Assert.Equal(returnRequest.Id, adjustment.ReturnRequestId);
        Assert.Equal(("return-request", "admin-decision", "Pending", "Approved"), Assert.Single(logger.Transitions));
        Assert.Equal(ReturnRequestStatus.Approved, (await db.ReturnRequests.SingleAsync()).Status);
    }

    [Fact]
    public async Task Admin_can_reject_return_with_reason_without_restoring_inventory()
    {
        await using var db = CreateDb();
        var returnRequest = await SeedReturnAsync(db);
        var inventory = new RecordingInventoryService();
        var logger = new RecordingTransitionLogger();
        var adminId = Guid.NewGuid();

        var response = await CreateAdminService(db, inventory, logger).DecideAsync(returnRequest.Id, adminId,
            new AdminReturnDecisionRequest(returnRequest.Version, ReturnRequestStatus.Rejected, "  Outside policy  "));

        Assert.Equal(ReturnRequestStatus.Rejected, response.Status);
        Assert.Equal("Outside policy", response.DecisionNote);
        Assert.Equal(adminId, response.DecidedByUserId);
        Assert.Empty(inventory.Restores);
        Assert.Equal(("return-request", "admin-decision", "Pending", "Rejected"), Assert.Single(logger.Transitions));
    }

    [Fact]
    public async Task Admin_decision_rejects_invalid_decision_or_missing_rejection_reason()
    {
        await using var db = CreateDb();
        var returnRequest = await SeedReturnAsync(db);
        var service = CreateAdminService(db, new RecordingInventoryService(), new RecordingTransitionLogger());

        var invalid = await Assert.ThrowsAsync<AdminReturnDecisionException>(() =>
            service.DecideAsync(returnRequest.Id, Guid.NewGuid(), new AdminReturnDecisionRequest(returnRequest.Version, ReturnRequestStatus.Pending, null)));
        var noReason = await Assert.ThrowsAsync<AdminReturnDecisionException>(() =>
            service.DecideAsync(returnRequest.Id, Guid.NewGuid(), new AdminReturnDecisionRequest(returnRequest.Version, ReturnRequestStatus.Rejected, " ")));

        Assert.Equal(AdminReturnDecisionFailure.InvalidDecision, invalid.Failure);
        Assert.Equal(AdminReturnDecisionFailure.InvalidDecision, noReason.Failure);
    }

    [Fact]
    public async Task Admin_decision_reports_missing_request_stale_version_and_non_pending_state()
    {
        await using var db = CreateDb();
        var returnRequest = await SeedReturnAsync(db);
        var service = CreateAdminService(db, new RecordingInventoryService(), new RecordingTransitionLogger());

        var missing = await Assert.ThrowsAsync<AdminReturnDecisionException>(() =>
            service.DecideAsync(Guid.NewGuid(), Guid.NewGuid(), new AdminReturnDecisionRequest(Guid.NewGuid(), ReturnRequestStatus.Approved, null)));
        var stale = await Assert.ThrowsAsync<AdminReturnDecisionException>(() =>
            service.DecideAsync(returnRequest.Id, Guid.NewGuid(), new AdminReturnDecisionRequest(Guid.NewGuid(), ReturnRequestStatus.Approved, null)));
        returnRequest.Decide(returnRequest.Version, ReturnRequestStatus.Rejected, Guid.NewGuid(), "Already decided", Now.AddMinutes(1));
        await db.SaveChangesAsync();
        var wrongState = await Assert.ThrowsAsync<AdminReturnDecisionException>(() =>
            service.DecideAsync(returnRequest.Id, Guid.NewGuid(), new AdminReturnDecisionRequest(returnRequest.Version, ReturnRequestStatus.Approved, null)));

        Assert.Equal(AdminReturnDecisionFailure.ReturnRequestNotFound, missing.Failure);
        Assert.Equal(AdminReturnDecisionFailure.ConcurrencyConflict, stale.Failure);
        Assert.Equal(AdminReturnDecisionFailure.StateConflict, wrongState.Failure);
    }

    [Fact]
    public async Task Admin_approval_does_not_persist_when_inventory_restore_fails()
    {
        await using var db = CreateDb();
        var returnRequest = await SeedReturnAsync(db);
        var service = CreateAdminService(db,
            new RecordingInventoryService(InventoryOperationResult.InsufficientStock), new RecordingTransitionLogger());

        var exception = await Assert.ThrowsAsync<AdminReturnDecisionException>(() =>
            service.DecideAsync(returnRequest.Id, Guid.NewGuid(), new AdminReturnDecisionRequest(returnRequest.Version, ReturnRequestStatus.Approved, null)));

        Assert.Equal(AdminReturnDecisionFailure.InventoryRestoreFailed, exception.Failure);
        Assert.Equal(ReturnRequestStatus.Pending, (await db.ReturnRequests.AsNoTracking().SingleAsync()).Status);
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"returns-{Guid.NewGuid():N}")
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static CreateReturnRequestService CreateService(ApplicationDbContext db) =>
        new(new ReturnRequestRepository(db), new FixedTimeProvider());

    private static AdminReturnDecisionService CreateAdminService(ApplicationDbContext db, IInventoryService inventory, IBusinessTransitionLogger logger) =>
        new(new AdminReturnDecisionRepository(db, inventory), new FixedTimeProvider(), logger);

    private static CreateReturnRequestRequest Request(Guid itemId, int quantity, string reason) =>
        new(reason, [new CreateReturnRequestItem(itemId, quantity)]);

    private static async Task<ReturnRequest> SeedReturnAsync(ApplicationDbContext db)
    {
        var userId = Guid.NewGuid();
        var order = CreateOrder(userId, OrderStatus.Delivered);
        var orderItem = Assert.Single(order.Items);
        var returnRequest = CreateReturn(order, orderItem, userId, 1);
        db.Orders.Add(order);
        db.ReturnRequests.Add(returnRequest);
        await db.SaveChangesAsync();
        return returnRequest;
    }

    private static ReturnRequest CreateReturn(Order order, OrderItem orderItem, Guid userId, int quantity) =>
        ReturnRequest.Create(order.Id, userId, "Return reason",
            [new ReturnRequestItemInput(order.Id, orderItem.Id, orderItem.ProductId, orderItem.ProductName, quantity, orderItem.UnitPrice)], Now);

    private static Order CreateOrder(Guid userId, OrderStatus status)
    {
        var order = Order.Create(userId,
            new OrderShippingAddressSnapshot("Recipient", "5550100", "Street", null, "City", null, "10000", "US"),
            [new OrderItemInput(Guid.NewGuid(), "Return product", 10m, 2)],
            20m, 0m, 0m, 0m, 0m, Now);
        if (status is OrderStatus.Delivered)
        {
            order.ConfirmPayment(Now.AddMinutes(1));
            order.AdvanceFulfillmentStatus(OrderStatus.Processing, Guid.NewGuid(), Now.AddMinutes(2));
            order.AdvanceFulfillmentStatus(OrderStatus.Shipped, Guid.NewGuid(), Now.AddMinutes(3));
            order.AdvanceFulfillmentStatus(OrderStatus.Delivered, Guid.NewGuid(), Now.AddMinutes(4));
        }
        else if (status is OrderStatus.Confirmed)
        {
            order.ConfirmPayment(Now.AddMinutes(1));
        }
        return order;
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now.AddMinutes(10);
    }

    private sealed class RecordingReturnRepository : IReturnRequestRepository
    {
        public int Calls { get; private set; }
        public Task<ReturnRequest> CreateAsync(Guid userId, Guid orderId, CreateReturnRequestRequest request,
            DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default)
        {
            Calls++;
            throw new InvalidOperationException("The repository must not be reached for invalid input.");
        }
    }

    private sealed class RecordingInventoryService(InventoryOperationResult result = InventoryOperationResult.Success) : IInventoryService
    {
        public List<InventoryAdjustment> Restores { get; } = [];
        public Task<InventoryOperationResult> ReserveAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default) => Task.FromResult(result);
        public Task<InventoryOperationResult> ReleaseAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default) => Task.FromResult(result);
        public Task<InventoryOperationResult> RestoreReturnedAsync(InventoryAdjustment adjustment, CancellationToken cancellationToken = default)
        {
            Restores.Add(adjustment);
            return Task.FromResult(result);
        }
    }

    private sealed class RecordingTransitionLogger : IBusinessTransitionLogger
    {
        public List<(string Aggregate, string Transition, string Previous, string Current)> Transitions { get; } = [];
        public void LogTransition(string aggregateType, string transitionName, string previousState, string currentState) =>
            Transitions.Add((aggregateType, transitionName, previousState, currentState));
    }
}
