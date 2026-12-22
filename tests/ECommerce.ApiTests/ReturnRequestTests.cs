using ECommerce.Domain.Orders;
using ECommerce.Application.Features.Returns.Create;

namespace ECommerce.ApiTests;

public sealed class ReturnRequestTests
{
    private static readonly DateTimeOffset Now = new(2030, 11, 3, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Creates_pending_request_with_order_item_snapshots()
    {
        var orderItemId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var request = ReturnRequest.Create(orderId, Guid.NewGuid(), "Damaged item", [new ReturnRequestItemInput(orderId, orderItemId, productId, "Product", 2, 15.50m)], Now);

        var item = Assert.Single(request.Items);
        Assert.Equal(ReturnRequestStatus.Pending, request.Status);
        Assert.Equal(orderItemId, item.OrderItemId);
        Assert.Equal(productId, item.ProductId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(15.50m, item.UnitPrice);
    }

    [Fact]
    public void Rejects_empty_reason_duplicate_lines_and_invalid_quantity()
    {
        var orderItemId = Guid.NewGuid();
        var first = new ReturnRequestItemInput(Guid.NewGuid(), orderItemId, Guid.NewGuid(), "Product", 1, 10m);
        var duplicate = first with { Quantity = 2 };

        Assert.Throws<ArgumentException>(() => ReturnRequest.Create(Guid.NewGuid(), Guid.NewGuid(), " ", [first], Now));
        Assert.Throws<ArgumentException>(() => ReturnRequest.Create(Guid.NewGuid(), Guid.NewGuid(), "Return", [first, duplicate], Now));
        Assert.Throws<ArgumentException>(() => ReturnRequest.Create(Guid.NewGuid(), Guid.NewGuid(), "Return", [first with { Quantity = 0 }], Now));
        Assert.Throws<ArgumentException>(() => ReturnRequest.Create(Guid.NewGuid(), Guid.NewGuid(), "Return", [first], Now));
    }

    [Theory]
    [InlineData(3, 1, 2, true)]
    [InlineData(3, 2, 2, false)]
    [InlineData(3, 3, 1, false)]
    [InlineData(3, -1, 1, false)]
    public void Enforces_cumulative_requested_quantity_against_ordered_quantity(
        int purchased,
        int priorReturns,
        int newRequest,
        bool expected)
    {
        Assert.Equal(expected, ReturnQuantityRules.CanRequest(purchased, priorReturns, newRequest));
    }

    [Fact]
    public void Admin_can_reject_pending_request_and_stale_or_repeated_decisions_fail()
    {
        var request = CreateRequest();
        var version = request.Version;
        var adminId = Guid.NewGuid();

        request.Decide(version, ReturnRequestStatus.Rejected, adminId, "Outside return window", Now.AddMinutes(1));

        Assert.Equal(ReturnRequestStatus.Rejected, request.Status);
        Assert.Equal(adminId, request.DecidedByUserId);
        Assert.Equal("Outside return window", request.DecisionNote);
        Assert.NotEqual(version, request.Version);
        Assert.Throws<ReturnRequestConcurrencyException>(() =>
            request.Decide(version, ReturnRequestStatus.Approved, adminId, null, Now.AddMinutes(2)));
        Assert.Throws<InvalidReturnRequestTransitionException>(() =>
            request.Decide(request.Version, ReturnRequestStatus.Approved, adminId, null, Now.AddMinutes(2)));
    }

    [Fact]
    public void Requires_rejection_reason_and_valid_decision()
    {
        var request = CreateRequest();

        Assert.Throws<ArgumentException>(() =>
            request.Decide(request.Version, ReturnRequestStatus.Rejected, Guid.NewGuid(), " ", Now.AddMinutes(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            request.Decide(request.Version, ReturnRequestStatus.Pending, Guid.NewGuid(), null, Now.AddMinutes(1)));
    }

    private static ReturnRequest CreateRequest()
    {
        var orderId = Guid.NewGuid();
        return ReturnRequest.Create(orderId, Guid.NewGuid(), "Damaged item",
            [new ReturnRequestItemInput(orderId, Guid.NewGuid(), Guid.NewGuid(), "Product", 1, 12m)], Now);
    }
}
