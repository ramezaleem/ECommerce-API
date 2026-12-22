using ECommerce.Application.Features.Reviews.Create;
using ECommerce.Domain.Catalog;
using FluentValidation;

namespace ECommerce.Application.Features.Reviews.Update;

public sealed record UpdateReviewRequest(Guid Version, int Rating, string? Comment);

public sealed class UpdateReviewRequestValidator : AbstractValidator<UpdateReviewRequest>
{
    public UpdateReviewRequestValidator()
    {
        RuleFor(request => request.Version).NotEmpty();
        RuleFor(request => request.Rating).InclusiveBetween(1, 5);
        RuleFor(request => request.Comment).MaximumLength(2000);
    }
}

public enum ReviewUpdateFailure
{
    InvalidRequest,
    ReviewNotFound,
    ConcurrencyConflict
}

public sealed class ReviewUpdateException : Exception
{
    public ReviewUpdateException(ReviewUpdateFailure failure) : base($"Review update failed: {failure}.") => Failure = failure;
    public ReviewUpdateFailure Failure { get; }
}

public interface IReviewUpdateRepository
{
    Task<ProductReview> UpdateAsync(Guid reviewId, Guid userId, UpdateReviewRequest request, CancellationToken cancellationToken = default);
}

public interface IUpdateReviewService
{
    Task<ReviewResponse> UpdateAsync(Guid reviewId, Guid userId, UpdateReviewRequest request, CancellationToken cancellationToken = default);
}

public sealed class UpdateReviewService : IUpdateReviewService
{
    private readonly IReviewUpdateRepository _repository;
    public UpdateReviewService(IReviewUpdateRepository repository) => _repository = repository;

    public async Task<ReviewResponse> UpdateAsync(Guid reviewId, Guid userId, UpdateReviewRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (reviewId == Guid.Empty || userId == Guid.Empty || request.Version == Guid.Empty || request.Rating is < 1 or > 5 || request.Comment?.Trim().Length > 2000)
            throw new ReviewUpdateException(ReviewUpdateFailure.InvalidRequest);

        var review = await _repository.UpdateAsync(reviewId, userId, request, cancellationToken);
        return new ReviewResponse(review.Id, review.ProductId, review.OrderId, review.Rating, review.Comment, review.CreatedAtUtc, review.Version, review.ModerationStatus);
    }
}
