using ECommerce.Application.Features.Reviews.Summary;

namespace ECommerce.ApiTests;

public sealed class ReviewRatingSummaryTests
{
    [Fact]
    public async Task Calculates_average_from_approved_review_aggregate()
    {
        var productId = Guid.NewGuid();
        var service = new ReviewRatingSummaryService(new FakeRepository(true, new ReviewRatingAggregate(3, 13)));

        var summary = await service.GetAsync(productId);

        Assert.Equal(productId, summary.ProductId);
        Assert.Equal(4.33m, summary.AverageRating);
        Assert.Equal(3, summary.ReviewCount);
    }

    [Fact]
    public async Task Returns_null_average_when_no_reviews_are_approved()
    {
        var service = new ReviewRatingSummaryService(new FakeRepository(true, new ReviewRatingAggregate(0, 0)));

        var summary = await service.GetAsync(Guid.NewGuid());

        Assert.Null(summary.AverageRating);
        Assert.Equal(0, summary.ReviewCount);
    }

    [Fact]
    public async Task Rejects_missing_or_inactive_product()
    {
        var service = new ReviewRatingSummaryService(new FakeRepository(false, new ReviewRatingAggregate(4, 20)));

        await Assert.ThrowsAsync<ReviewRatingSummaryNotFoundException>(() => service.GetAsync(Guid.NewGuid()));
    }

    private sealed class FakeRepository(bool isActive, ReviewRatingAggregate aggregate) : IReviewRatingSummaryRepository
    {
        public Task<bool> IsActiveProductAsync(Guid productId, CancellationToken cancellationToken = default) => Task.FromResult(isActive);
        public Task<ReviewRatingAggregate> GetApprovedAggregateAsync(Guid productId, CancellationToken cancellationToken = default) => Task.FromResult(aggregate);
    }
}
