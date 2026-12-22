using ECommerce.Domain.Catalog;

namespace ECommerce.ApiTests;

public sealed class ProductReviewTests
{
    private static readonly DateTimeOffset Now = new(2030, 10, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Creates_review_and_normalizes_optional_comment()
    {
        var review = ProductReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 5, "  Great product  ", Now);

        Assert.Equal(5, review.Rating);
        Assert.Equal("Great product", review.Comment);
        Assert.Equal(Now, review.CreatedAtUtc);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rejects_rating_outside_supported_range(int rating) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ProductReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), rating, null, Now));

    [Fact]
    public void Rejects_long_comment_and_non_utc_timestamp()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ProductReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4, new string('x', 2001), Now));
        Assert.Throws<ArgumentException>(() => ProductReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4, null, Now.ToOffset(TimeSpan.FromHours(1))));
    }

    [Fact]
    public void Updates_review_with_expected_version_and_rejects_stale_version()
    {
        var review = ProductReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 3, "Initial", Now);
        var expectedVersion = review.Version;

        review.Update(expectedVersion, 5, "Updated");

        Assert.Equal(5, review.Rating);
        Assert.Equal("Updated", review.Comment);
        Assert.NotEqual(expectedVersion, review.Version);
        Assert.Throws<ProductReviewConcurrencyException>(() => review.Update(expectedVersion, 4, "Stale write"));
    }

    [Fact]
    public void Moderates_review_and_requires_remoderation_after_author_edit()
    {
        var review = ProductReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4, "Review", Now);
        var moderatorId = Guid.NewGuid();
        var initialVersion = review.Version;

        review.Moderate(initialVersion, ReviewModerationStatus.Approved, moderatorId, "Looks good", Now.AddMinutes(1));

        Assert.Equal(ReviewModerationStatus.Approved, review.ModerationStatus);
        Assert.Equal(moderatorId, review.ModeratorUserId);
        Assert.Equal("Looks good", review.ModerationNote);
        Assert.Throws<ProductReviewConcurrencyException>(() =>
            review.Moderate(initialVersion, ReviewModerationStatus.Rejected, moderatorId, null, Now.AddMinutes(2)));

        var moderatedVersion = review.Version;
        review.Update(moderatedVersion, 2, "Edited after moderation");
        Assert.Equal(ReviewModerationStatus.Pending, review.ModerationStatus);
        Assert.Null(review.ModeratorUserId);
        Assert.Null(review.ModeratedAtUtc);
    }

    [Fact]
    public void Rejects_pending_status_as_a_moderation_decision()
    {
        var review = ProductReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4, null, Now);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            review.Moderate(review.Version, ReviewModerationStatus.Pending, Guid.NewGuid(), null, Now.AddMinutes(1)));
    }
}
