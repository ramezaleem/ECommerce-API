namespace ECommerce.Domain.Catalog;

public enum ReviewModerationStatus
{
    Pending,
    Approved,
    Rejected
}

public sealed class ProductReview
{
    private ProductReview() { }

    private ProductReview(Guid productId, Guid userId, Guid orderId, int rating, string? comment, DateTimeOffset createdAtUtc)
    {
        Id = Guid.NewGuid();
        ProductId = productId;
        UserId = userId;
        OrderId = orderId;
        Rating = rating;
        Comment = Normalize(comment);
        CreatedAtUtc = createdAtUtc;
        Version = Guid.NewGuid();
        ModerationStatus = ReviewModerationStatus.Pending;
    }

    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid OrderId { get; private set; }
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public Guid Version { get; private set; }
    public ReviewModerationStatus ModerationStatus { get; private set; }
    public Guid? ModeratorUserId { get; private set; }
    public DateTimeOffset? ModeratedAtUtc { get; private set; }
    public string? ModerationNote { get; private set; }

    public void Update(Guid expectedVersion, int rating, string? comment)
    {
        if (expectedVersion == Guid.Empty || expectedVersion != Version)
            throw new ProductReviewConcurrencyException();
        if (rating is < 1 or > 5)
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5.");
        if (comment?.Trim().Length > 2000)
            throw new ArgumentOutOfRangeException(nameof(comment), "Review comment cannot exceed 2000 characters.");
        Rating = rating;
        Comment = Normalize(comment);
        ModerationStatus = ReviewModerationStatus.Pending;
        ModeratorUserId = null;
        ModeratedAtUtc = null;
        ModerationNote = null;
        Version = Guid.NewGuid();
    }

    public void Moderate(Guid expectedVersion, ReviewModerationStatus status, Guid moderatorUserId, string? note, DateTimeOffset moderatedAtUtc)
    {
        if (expectedVersion == Guid.Empty || expectedVersion != Version)
            throw new ProductReviewConcurrencyException();
        if (status is not (ReviewModerationStatus.Approved or ReviewModerationStatus.Rejected))
            throw new ArgumentOutOfRangeException(nameof(status), "Moderation must approve or reject the review.");
        if (moderatorUserId == Guid.Empty)
            throw new ArgumentException("A moderator is required.", nameof(moderatorUserId));
        if (note?.Trim().Length > 500)
            throw new ArgumentOutOfRangeException(nameof(note), "Moderation note cannot exceed 500 characters.");
        if (moderatedAtUtc.Offset != TimeSpan.Zero || moderatedAtUtc < CreatedAtUtc)
            throw new ArgumentException("Moderation timestamp must be UTC and cannot precede review creation.", nameof(moderatedAtUtc));

        ModerationStatus = status;
        ModeratorUserId = moderatorUserId;
        ModeratedAtUtc = moderatedAtUtc;
        ModerationNote = Normalize(note);
        Version = Guid.NewGuid();
    }

    public static ProductReview Create(Guid productId, Guid userId, Guid orderId, int rating, string? comment, DateTimeOffset createdAtUtc)
    {
        if (productId == Guid.Empty || userId == Guid.Empty || orderId == Guid.Empty)
            throw new ArgumentException("Product, user, and qualifying order are required.");
        if (rating is < 1 or > 5)
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be between 1 and 5.");
        if (comment?.Trim().Length > 2000)
            throw new ArgumentOutOfRangeException(nameof(comment), "Review comment cannot exceed 2000 characters.");
        if (createdAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("Review timestamp must be UTC.", nameof(createdAtUtc));

        return new ProductReview(productId, userId, orderId, rating, comment, createdAtUtc);
    }

    private static string? Normalize(string? comment) => string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
}

public sealed class ProductReviewConcurrencyException : Exception
{
    public ProductReviewConcurrencyException() : base("Review changed since it was read. Reload it and retry.") { }
}
