using ECommerce.Domain.Catalog;
using FluentValidation;

namespace ECommerce.Application.Features.Reviews.Create;

public sealed record CreateReviewRequest(Guid OrderId, int Rating, string? Comment);
public sealed record ReviewResponse(Guid Id, Guid ProductId, Guid OrderId, int Rating, string? Comment, DateTimeOffset CreatedAtUtc, Guid Version, ReviewModerationStatus ModerationStatus);

public sealed class CreateReviewRequestValidator : AbstractValidator<CreateReviewRequest>
{
    public CreateReviewRequestValidator()
    {
        RuleFor(request => request.OrderId).NotEmpty();
        RuleFor(request => request.Rating).InclusiveBetween(1, 5);
        RuleFor(request => request.Comment).MaximumLength(2000);
    }
}

public enum ReviewCreationFailure
{
    InvalidRequest,
    ProductNotFound,
    OrderNotFound,
    ProductNotPurchased,
    OrderNotPaid,
    PurchaseNotVerified,
    DuplicateReview
}

public sealed class ReviewCreationException : Exception
{
    public ReviewCreationException(ReviewCreationFailure failure) : base($"Review creation failed: {failure}.") => Failure = failure;
    public ReviewCreationFailure Failure { get; }
}

public interface IReviewCreationRepository
{
    Task<ProductReview> CreateAsync(Guid userId, Guid productId, CreateReviewRequest request, DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default);
}

public interface ICreateReviewService
{
    Task<ReviewResponse> CreateAsync(Guid userId, Guid productId, CreateReviewRequest request, CancellationToken cancellationToken = default);
}

public sealed class CreateReviewService : ICreateReviewService
{
    private readonly IReviewCreationRepository _repository;
    private readonly TimeProvider _clock;

    public CreateReviewService(IReviewCreationRepository repository, TimeProvider clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task<ReviewResponse> CreateAsync(Guid userId, Guid productId, CreateReviewRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (userId == Guid.Empty || productId == Guid.Empty || request.OrderId == Guid.Empty || request.Rating is < 1 or > 5 || request.Comment?.Trim().Length > 2000)
            throw new ReviewCreationException(ReviewCreationFailure.InvalidRequest);

        var review = await _repository.CreateAsync(userId, productId, request, _clock.GetUtcNow(), cancellationToken);
        return new ReviewResponse(review.Id, review.ProductId, review.OrderId, review.Rating, review.Comment, review.CreatedAtUtc, review.Version, review.ModerationStatus);
    }
}
