using ECommerce.API.Authorization;
using ECommerce.API.Controllers;
using ECommerce.Application.Features.Orders.AdminStatus;
using ECommerce.Domain.Orders;
using Microsoft.AspNetCore.Authorization;

namespace ECommerce.ApiTests;

public sealed class AdminOrderStatusTests
{
    private static readonly DateTimeOffset Now = new(2031, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Advances_confirmed_order_and_records_admin_actor()
    {
        var order = CreateOrder();
        order.ConfirmPayment(Now.AddMinutes(-1));
        var actorId = Guid.NewGuid();
        var repository = new FakeRepository(order);
        var service = new AdminOrderStatusService(repository, new AdminOrderStatusRequestValidator(), new FixedTimeProvider());

        var response = await service.AdvanceAsync(order.Id, actorId, new AdminOrderStatusRequest(OrderStatus.Processing));

        Assert.Equal(OrderStatus.Processing, response.Status);
        Assert.Equal(actorId, Assert.Single(order.StatusHistory.Where(entry => entry.ToStatus == OrderStatus.Processing)).ChangedByUserId);
        Assert.Equal(actorId, repository.ActorId);
    }

    [Theory]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.PaymentFailed)]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.PendingPayment)]
    public void Rejects_admin_targets_outside_fulfillment_statuses(OrderStatus status)
    {
        var validator = new AdminOrderStatusRequestValidator();

        Assert.False(validator.Validate(new AdminOrderStatusRequest(status)).IsValid);
    }

    [Fact]
    public async Task Rejects_transition_from_invalid_current_state()
    {
        var order = CreateOrder();
        var service = new AdminOrderStatusService(new FakeRepository(order), new AdminOrderStatusRequestValidator(), new FixedTimeProvider());

        var exception = await Assert.ThrowsAsync<AdminOrderStatusException>(() =>
            service.AdvanceAsync(order.Id, Guid.NewGuid(), new AdminOrderStatusRequest(OrderStatus.Processing)));

        Assert.Equal(AdminOrderStatusFailure.TransitionNotAllowed, exception.Failure);
    }

    [Fact]
    public void Admin_status_endpoint_requires_admin_policy()
    {
        var authorization = Assert.Single(
            typeof(AdminOrdersController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
                .Cast<AuthorizeAttribute>());

        Assert.Equal(AuthorizationPolicies.Admin, authorization.Policy);
    }

    private static Order CreateOrder() => Order.Create(
        Guid.NewGuid(),
        new OrderShippingAddressSnapshot("Name", "5550100", "Street", null, "City", null, "10000", "US"),
        [new OrderItemInput(Guid.NewGuid(), "Product", 10m, 1)],
        10m, 0m, 0m, 0m, 0m, Now.AddMinutes(-2));

    private sealed class FakeRepository(Order order) : IAdminOrderStatusRepository
    {
        public Guid ActorId { get; private set; }

        public Task<Order> AdvanceAsync(
            Guid orderId,
            Guid actorUserId,
            OrderStatus targetStatus,
            DateTimeOffset updatedAtUtc,
            CancellationToken cancellationToken = default)
        {
            if (order.Id != orderId)
            {
                throw new AdminOrderStatusException(AdminOrderStatusFailure.OrderNotFound);
            }

            ActorId = actorUserId;
            try
            {
                order.AdvanceFulfillmentStatus(targetStatus, actorUserId, updatedAtUtc);
            }
            catch (InvalidOrderStateTransitionException)
            {
                throw new AdminOrderStatusException(AdminOrderStatusFailure.TransitionNotAllowed);
            }

            return Task.FromResult(order);
        }
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
