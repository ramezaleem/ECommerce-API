using ECommerce.Domain.Catalog;
using ECommerce.Application.Abstractions.Logging;
using FluentValidation;

namespace ECommerce.Application.Features.Reviews.Admin;

public sealed record ModerateReviewRequest(Guid Version, ReviewModerationStatus Status, string? Note);
public sealed record ReviewModerationResponse(
    Guid Id,
    Guid ProductId,
    Guid UserId,
    Guid OrderId,
    int Rating,
    string? Comment,
    ReviewModerationStatus Status,
    Guid? ModeratorUserId,
    DateTimeOffset? ModeratedAtUtc,
    string? ModerationNote,
    Guid Version);

public sealed class ModerateReviewRequestValidator : AbstractValidator<ModerateReviewRequest>
{
    public ModerateReviewRequestValidator()
    {
        RuleFor(request => request.Version).NotEmpty();
        RuleFor(request => request.Status).Must(status => status is ReviewModerationStatus.Approved or ReviewModerationStatus.Rejected)
            .WithMessage("A review must be approved or rejected.");
        RuleFor(request => request.Note).MaximumLength(500);
    }
}

public enum ReviewModerationFailure
{
    ReviewNotFound,
    ConcurrencyConflict,
    InvalidDecision
}

public sealed class ReviewModerationException : Exception
{
    public ReviewModerationException(ReviewModerationFailure failure) : base($"Review moderation failed: {failure}.") => Failure = failure;
    public ReviewModerationFailure Failure { get; }
}

public interface IReviewModerationRepository
{
    Task<IReadOnlyList<ProductReview>> ListAsync(ReviewModerationStatus? status, CancellationToken cancellationToken = default);
    Task<ProductReview?> FindAsync(Guid reviewId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IReviewModerationService
{
    Task<IReadOnlyList<ReviewModerationResponse>> ListAsync(ReviewModerationStatus? status, CancellationToken cancellationToken = default);
    Task<ReviewModerationResponse> ModerateAsync(Guid reviewId, Guid moderatorUserId, ModerateReviewRequest request, CancellationToken cancellationToken = default);
}

public sealed class ReviewModerationService : IReviewModerationService
{
    private readonly IReviewModerationRepository _repository;
    private readonly TimeProvider _clock;
    private readonly IBusinessTransitionLogger _transitionLogger;

    public ReviewModerationService(IReviewModerationRepository repository, TimeProvider clock, IBusinessTransitionLogger transitionLogger)
    {
        _repository = repository;
        _clock = clock;
        _transitionLogger = transitionLogger;
    }

    public async Task<IReadOnlyList<ReviewModerationResponse>> ListAsync(ReviewModerationStatus? status, CancellationToken cancellationToken = default) =>
        (await _repository.ListAsync(status, cancellationToken)).Select(Map).ToArray();

    public async Task<ReviewModerationResponse> ModerateAsync(Guid reviewId, Guid moderatorUserId, ModerateReviewRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (reviewId == Guid.Empty || moderatorUserId == Guid.Empty || request.Version == Guid.Empty ||
            request.Status is not (ReviewModerationStatus.Approved or ReviewModerationStatus.Rejected) || request.Note?.Trim().Length > 500)
            throw new ReviewModerationException(ReviewModerationFailure.InvalidDecision);

        var review = await _repository.FindAsync(reviewId, cancellationToken)
            ?? throw new ReviewModerationException(ReviewModerationFailure.ReviewNotFound);
        var previousStatus = review.ModerationStatus;
        try
        {
            review.Moderate(request.Version, request.Status, moderatorUserId, request.Note, _clock.GetUtcNow());
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch (ProductReviewConcurrencyException)
        {
            throw new ReviewModerationException(ReviewModerationFailure.ConcurrencyConflict);
        }
        _transitionLogger.LogTransition("product-review", "admin-moderation", previousStatus.ToString(), review.ModerationStatus.ToString());
        return Map(review);
    }

    private static ReviewModerationResponse Map(ProductReview review) => new(
        review.Id, review.ProductId, review.UserId, review.OrderId, review.Rating, review.Comment,
        review.ModerationStatus, review.ModeratorUserId, review.ModeratedAtUtc, review.ModerationNote, review.Version);
}
