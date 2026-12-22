namespace ECommerce.Application.Features.Reviews.Summary;

public sealed record ReviewRatingSummaryResponse(Guid ProductId, decimal? AverageRating, int ReviewCount);
public sealed record ReviewRatingAggregate(int Count, int RatingTotal);

public interface IReviewRatingSummaryRepository
{
    Task<bool> IsActiveProductAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<ReviewRatingAggregate> GetApprovedAggregateAsync(Guid productId, CancellationToken cancellationToken = default);
}

public interface IReviewRatingSummaryService
{
    Task<ReviewRatingSummaryResponse> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}

public sealed class ReviewRatingSummaryNotFoundException : Exception
{
    public ReviewRatingSummaryNotFoundException() : base("Product was not found.") { }
}

public sealed class ReviewRatingSummaryService : IReviewRatingSummaryService
{
    private readonly IReviewRatingSummaryRepository _repository;
    public ReviewRatingSummaryService(IReviewRatingSummaryRepository repository) => _repository = repository;

    public async Task<ReviewRatingSummaryResponse> GetAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        if (productId == Guid.Empty || !await _repository.IsActiveProductAsync(productId, cancellationToken))
            throw new ReviewRatingSummaryNotFoundException();

        var aggregate = await _repository.GetApprovedAggregateAsync(productId, cancellationToken);
        var average = aggregate.Count == 0
            ? (decimal?)null
            : decimal.Round(aggregate.RatingTotal / (decimal)aggregate.Count, 2, MidpointRounding.AwayFromZero);
        return new ReviewRatingSummaryResponse(productId, average, aggregate.Count);
    }
}
