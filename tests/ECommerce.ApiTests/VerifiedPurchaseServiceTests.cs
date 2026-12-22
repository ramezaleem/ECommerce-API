using ECommerce.Application.Features.Reviews.Create;
using ECommerce.Domain.Orders;

namespace ECommerce.ApiTests;

public sealed class VerifiedPurchaseServiceTests
{
    [Theory]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Processing)]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    public async Task Accepts_owned_order_containing_product_after_payment(OrderStatus status)
    {
        var service = new VerifiedPurchaseService(new FakeRepository(new VerifiedPurchaseEvidence(status, true)));

        var result = await service.VerifyAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.True(result.IsVerified);
        Assert.Equal(VerifiedPurchaseFailure.None, result.Failure);
    }

    [Theory]
    [InlineData(OrderStatus.PendingPayment, true, VerifiedPurchaseFailure.OrderNotPaid)]
    [InlineData(OrderStatus.PaymentFailed, true, VerifiedPurchaseFailure.OrderNotPaid)]
    [InlineData(OrderStatus.Cancelled, true, VerifiedPurchaseFailure.OrderNotPaid)]
    [InlineData(OrderStatus.Delivered, false, VerifiedPurchaseFailure.ProductNotPurchased)]
    public async Task Rejects_order_without_completed_purchase_evidence(
        OrderStatus status,
        bool containsProduct,
        VerifiedPurchaseFailure failure)
    {
        var service = new VerifiedPurchaseService(new FakeRepository(new VerifiedPurchaseEvidence(status, containsProduct)));

        var result = await service.VerifyAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.False(result.IsVerified);
        Assert.Equal(failure, result.Failure);
    }

    [Fact]
    public async Task Rejects_missing_or_foreign_order()
    {
        var service = new VerifiedPurchaseService(new FakeRepository(null));

        var result = await service.VerifyAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(VerifiedPurchaseFailure.OrderNotFound, result.Failure);
    }

    private sealed class FakeRepository(VerifiedPurchaseEvidence? evidence) : IVerifiedPurchaseRepository
    {
        public Task<VerifiedPurchaseEvidence?> FindEvidenceAsync(Guid userId, Guid orderId, Guid productId, CancellationToken cancellationToken = default) =>
            Task.FromResult(evidence);
    }
}
