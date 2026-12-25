using ECommerce.Application.Features.Reviews.Create;
using ECommerce.Application.Features.Reviews.Admin;
using ECommerce.Application.Features.Reviews.Update;
using ECommerce.Application.Abstractions.Logging;
using ECommerce.Domain.Catalog;
using ECommerce.Domain.Orders;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.IntegrationTests;

public sealed class ReviewApplicationServiceInMemoryTests
{
    private static readonly DateTimeOffset Now = new(2032, 5, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Create_review_accepts_owned_paid_purchase_and_persists_pending_review()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var product = CreateProduct();
        var productId = product.Id;
        var order = CreateOrder(userId, productId, OrderStatus.Confirmed);
        db.Products.Add(product);
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var response = await service.CreateAsync(userId, productId, new CreateReviewRequest(order.Id, 5, "  Great item  "));

        var persisted = await db.ProductReviews.SingleAsync();
        Assert.Equal(userId, persisted.UserId);
        Assert.Equal(productId, response.ProductId);
        Assert.Equal(order.Id, response.OrderId);
        Assert.Equal(ReviewModerationStatus.Pending, response.ModerationStatus);
        Assert.Equal("Great item", persisted.Comment);
    }

    [Fact]
    public async Task Create_review_rejects_invalid_request_before_repository_call()
    {
        var repository = new RecordingReviewRepository();
        var service = new CreateReviewService(repository, new FixedTimeProvider());

        var exception = await Assert.ThrowsAsync<ReviewCreationException>(() =>
            service.CreateAsync(Guid.NewGuid(), Guid.NewGuid(), new CreateReviewRequest(Guid.NewGuid(), 0, null)));

        Assert.Equal(ReviewCreationFailure.InvalidRequest, exception.Failure);
        Assert.Equal(0, repository.Calls);
    }

    [Fact]
    public async Task Create_review_hides_missing_or_foreign_order()
    {
        await using var db = CreateDb();
        var ownerId = Guid.NewGuid();
        var product = CreateProduct();
        var productId = product.Id;
        var order = CreateOrder(ownerId, productId, OrderStatus.Confirmed);
        db.Products.Add(product);
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var missingOrder = await Assert.ThrowsAsync<ReviewCreationException>(() =>
            service.CreateAsync(ownerId, productId, new CreateReviewRequest(Guid.NewGuid(), 5, null)));
        var foreignOrder = await Assert.ThrowsAsync<ReviewCreationException>(() =>
            service.CreateAsync(Guid.NewGuid(), productId, new CreateReviewRequest(order.Id, 5, null)));

        Assert.Equal(ReviewCreationFailure.OrderNotFound, missingOrder.Failure);
        Assert.Equal(ReviewCreationFailure.OrderNotFound, foreignOrder.Failure);
        Assert.Empty(db.ProductReviews);
    }

    [Fact]
    public async Task Create_review_rejects_product_not_in_order_and_order_without_paid_status()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        var product = CreateProduct();
        var productId = product.Id;
        var notPurchasedOrder = CreateOrder(userId, Guid.NewGuid(), OrderStatus.Confirmed);
        var pendingOrder = CreateOrder(userId, productId, OrderStatus.PendingPayment);
        db.Products.Add(product);
        db.Orders.AddRange(notPurchasedOrder, pendingOrder);
        await db.SaveChangesAsync();
        var service = CreateService(db);

        var notPurchased = await Assert.ThrowsAsync<ReviewCreationException>(() =>
            service.CreateAsync(userId, productId, new CreateReviewRequest(notPurchasedOrder.Id, 5, null)));
        var unpaid = await Assert.ThrowsAsync<ReviewCreationException>(() =>
            service.CreateAsync(userId, productId, new CreateReviewRequest(pendingOrder.Id, 5, null)));

        Assert.Equal(ReviewCreationFailure.ProductNotPurchased, notPurchased.Failure);
        Assert.Equal(ReviewCreationFailure.OrderNotPaid, unpaid.Failure);
        Assert.Empty(db.ProductReviews);
    }

    [Fact]
    public async Task Create_review_propagates_duplicate_review_conflict()
    {
        var service = new CreateReviewService(new DuplicateReviewRepository(), new FixedTimeProvider());

        var exception = await Assert.ThrowsAsync<ReviewCreationException>(() =>
            service.CreateAsync(Guid.NewGuid(), Guid.NewGuid(), new CreateReviewRequest(Guid.NewGuid(), 4, "Good")));

        Assert.Equal(ReviewCreationFailure.DuplicateReview, exception.Failure);
    }

    [Fact]
    public async Task Review_moderation_approves_review_persists_actor_and_logs_transition()
    {
        await using var db = CreateDb();
        var review = CreateReview();
        db.ProductReviews.Add(review);
        await db.SaveChangesAsync();
        var originalVersion = review.Version;
        var logger = new RecordingTransitionLogger();
        var service = CreateModerationService(db, logger);
        var moderatorId = Guid.NewGuid();

        var response = await service.ModerateAsync(review.Id, moderatorId,
            new ModerateReviewRequest(review.Version, ReviewModerationStatus.Approved, "  Approved  "));

        var persisted = await db.ProductReviews.SingleAsync();
        Assert.Equal(ReviewModerationStatus.Approved, response.Status);
        Assert.Equal(moderatorId, persisted.ModeratorUserId);
        Assert.Equal("Approved", persisted.ModerationNote);
        Assert.NotEqual(originalVersion, response.Version);
        Assert.Equal(("product-review", "admin-moderation", "Pending", "Approved"), Assert.Single(logger.Transitions));
    }

    [Fact]
    public async Task Review_moderation_rejects_review_with_reason_and_audit_transition()
    {
        await using var db = CreateDb();
        var review = CreateReview();
        db.ProductReviews.Add(review);
        await db.SaveChangesAsync();
        var logger = new RecordingTransitionLogger();
        var service = CreateModerationService(db, logger);
        var moderatorId = Guid.NewGuid();

        var response = await service.ModerateAsync(review.Id, moderatorId,
            new ModerateReviewRequest(review.Version, ReviewModerationStatus.Rejected, "  Not relevant  "));

        Assert.Equal(ReviewModerationStatus.Rejected, response.Status);
        Assert.Equal(moderatorId, response.ModeratorUserId);
        Assert.Equal("Not relevant", response.ModerationNote);
        Assert.Equal(("product-review", "admin-moderation", "Pending", "Rejected"), Assert.Single(logger.Transitions));
    }

    [Fact]
    public async Task Review_moderation_filters_list_by_status()
    {
        await using var db = CreateDb();
        var pending = CreateReview();
        var approved = CreateReview();
        approved.Moderate(approved.Version, ReviewModerationStatus.Approved, Guid.NewGuid(), null, Now.AddMinutes(1));
        db.ProductReviews.AddRange(pending, approved);
        await db.SaveChangesAsync();
        var service = CreateModerationService(db, new RecordingTransitionLogger());

        var result = await service.ListAsync(ReviewModerationStatus.Pending);

        Assert.Equal(pending.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task Review_moderation_rejects_invalid_or_missing_decision_without_audit()
    {
        await using var db = CreateDb();
        var review = CreateReview();
        db.ProductReviews.Add(review);
        await db.SaveChangesAsync();
        var logger = new RecordingTransitionLogger();
        var service = CreateModerationService(db, logger);

        var invalid = await Assert.ThrowsAsync<ReviewModerationException>(() =>
            service.ModerateAsync(review.Id, Guid.NewGuid(),
                new ModerateReviewRequest(review.Version, ReviewModerationStatus.Pending, null)));
        var missingModerator = await Assert.ThrowsAsync<ReviewModerationException>(() =>
            service.ModerateAsync(review.Id, Guid.Empty,
                new ModerateReviewRequest(review.Version, ReviewModerationStatus.Approved, null)));
        var missing = await Assert.ThrowsAsync<ReviewModerationException>(() =>
            service.ModerateAsync(Guid.NewGuid(), Guid.NewGuid(),
                new ModerateReviewRequest(Guid.NewGuid(), ReviewModerationStatus.Rejected, "Reason")));

        Assert.Equal(ReviewModerationFailure.InvalidDecision, invalid.Failure);
        Assert.Equal(ReviewModerationFailure.InvalidDecision, missingModerator.Failure);
        Assert.Equal(ReviewModerationFailure.ReviewNotFound, missing.Failure);
        Assert.Empty(logger.Transitions);
        Assert.Equal(ReviewModerationStatus.Pending, (await db.ProductReviews.SingleAsync()).ModerationStatus);
    }

    [Fact]
    public async Task Review_moderation_rejects_stale_version_and_does_not_log_failed_transition()
    {
        await using var db = CreateDb();
        var review = CreateReview();
        db.ProductReviews.Add(review);
        await db.SaveChangesAsync();
        var logger = new RecordingTransitionLogger();
        var service = CreateModerationService(db, logger);

        var exception = await Assert.ThrowsAsync<ReviewModerationException>(() =>
            service.ModerateAsync(review.Id, Guid.NewGuid(),
                new ModerateReviewRequest(Guid.NewGuid(), ReviewModerationStatus.Rejected, "Not acceptable")));

        Assert.Equal(ReviewModerationFailure.ConcurrencyConflict, exception.Failure);
        Assert.Empty(logger.Transitions);
        Assert.Equal(ReviewModerationStatus.Pending, (await db.ProductReviews.SingleAsync()).ModerationStatus);
    }

    [Fact]
    public async Task Update_review_saves_owned_edit_and_resets_moderation_state()
    {
        await using var db = CreateDb();
        var review = CreateReview();
        review.Moderate(review.Version, ReviewModerationStatus.Approved, Guid.NewGuid(), "Approved", Now.AddMinutes(1));
        var originalVersion = review.Version;
        db.ProductReviews.Add(review);
        await db.SaveChangesAsync();
        var service = new UpdateReviewService(new ReviewUpdateRepository(db));

        var response = await service.UpdateAsync(review.Id, review.UserId,
            new UpdateReviewRequest(originalVersion, 2, "  Updated review  "));
        var persisted = await db.ProductReviews.SingleAsync();

        Assert.Equal(2, response.Rating);
        Assert.Equal("Updated review", response.Comment);
        Assert.Equal(ReviewModerationStatus.Pending, response.ModerationStatus);
        Assert.Null(persisted.ModeratorUserId);
        Assert.Null(persisted.ModeratedAtUtc);
        Assert.NotEqual(originalVersion, response.Version);
    }

    [Fact]
    public async Task Update_review_rejects_invalid_request_before_repository_call()
    {
        var repository = new RecordingUpdateRepository();
        var service = new UpdateReviewService(repository);

        var invalidRating = await Assert.ThrowsAsync<ReviewUpdateException>(() =>
            service.UpdateAsync(Guid.NewGuid(), Guid.NewGuid(), new UpdateReviewRequest(Guid.NewGuid(), 0, null)));
        var emptyVersion = await Assert.ThrowsAsync<ReviewUpdateException>(() =>
            service.UpdateAsync(Guid.NewGuid(), Guid.NewGuid(), new UpdateReviewRequest(Guid.Empty, 4, null)));
        var longComment = await Assert.ThrowsAsync<ReviewUpdateException>(() =>
            service.UpdateAsync(Guid.NewGuid(), Guid.NewGuid(), new UpdateReviewRequest(Guid.NewGuid(), 4, new string('x', 2001))));

        Assert.Equal(ReviewUpdateFailure.InvalidRequest, invalidRating.Failure);
        Assert.Equal(ReviewUpdateFailure.InvalidRequest, emptyVersion.Failure);
        Assert.Equal(ReviewUpdateFailure.InvalidRequest, longComment.Failure);
        Assert.Equal(0, repository.Calls);
    }

    [Fact]
    public async Task Update_review_hides_missing_and_foreign_reviews()
    {
        await using var db = CreateDb();
        var review = CreateReview();
        db.ProductReviews.Add(review);
        await db.SaveChangesAsync();
        var service = new UpdateReviewService(new ReviewUpdateRepository(db));

        var missing = await Assert.ThrowsAsync<ReviewUpdateException>(() =>
            service.UpdateAsync(Guid.NewGuid(), review.UserId, new UpdateReviewRequest(Guid.NewGuid(), 4, null)));
        var foreign = await Assert.ThrowsAsync<ReviewUpdateException>(() =>
            service.UpdateAsync(review.Id, Guid.NewGuid(), new UpdateReviewRequest(review.Version, 4, null)));

        Assert.Equal(ReviewUpdateFailure.ReviewNotFound, missing.Failure);
        Assert.Equal(ReviewUpdateFailure.ReviewNotFound, foreign.Failure);
        Assert.Equal(4, (await db.ProductReviews.SingleAsync()).Rating);
    }

    [Fact]
    public async Task Update_review_reports_stale_version_without_changing_saved_review()
    {
        await using var db = CreateDb();
        var review = CreateReview();
        db.ProductReviews.Add(review);
        await db.SaveChangesAsync();
        var service = new UpdateReviewService(new ReviewUpdateRepository(db));

        var exception = await Assert.ThrowsAsync<ReviewUpdateException>(() =>
            service.UpdateAsync(review.Id, review.UserId, new UpdateReviewRequest(Guid.NewGuid(), 1, "Stale")));

        Assert.Equal(ReviewUpdateFailure.ConcurrencyConflict, exception.Failure);
        Assert.Equal(4, (await db.ProductReviews.SingleAsync()).Rating);
    }

    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"reviews-create-{Guid.NewGuid():N}")
            .Options;
        return new ApplicationDbContext(options);
    }

    private static CreateReviewService CreateService(ApplicationDbContext db)
    {
        var verifiedPurchase = new VerifiedPurchaseService(new VerifiedPurchaseRepository(db));
        return new CreateReviewService(new ReviewCreationRepository(db, verifiedPurchase), new FixedTimeProvider());
    }

    private static ReviewModerationService CreateModerationService(ApplicationDbContext db, IBusinessTransitionLogger logger) =>
        new(new ReviewModerationRepository(db), new FixedTimeProvider(), logger);

    private static ProductReview CreateReview() =>
        ProductReview.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 4, "Review", Now);

    private static Product CreateProduct() => Product.Create(
        "Review product", $"review-product-{Guid.NewGuid():N}", null, 20m, 10, Guid.NewGuid(), false, Now);

    private static Order CreateOrder(Guid userId, Guid productId, OrderStatus status)
    {
        var order = Order.Create(
            userId,
            new OrderShippingAddressSnapshot("Recipient", "5550100", "Street", null, "City", null, "10000", "US"),
            [new OrderItemInput(productId, "Review product snapshot", 10m, 2)],
            20m, 0m, 0m, 0m, 0m, Now);
        if (status == OrderStatus.Confirmed)
            order.ConfirmPayment(Now.AddMinutes(1));
        return order;
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class RecordingReviewRepository : IReviewCreationRepository
    {
        public int Calls { get; private set; }

        public Task<ProductReview> CreateAsync(Guid userId, Guid productId, CreateReviewRequest request,
            DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default)
        {
            Calls++;
            throw new InvalidOperationException("The repository must not be reached for invalid input.");
        }
    }

    private sealed class RecordingUpdateRepository : IReviewUpdateRepository
    {
        public int Calls { get; private set; }

        public Task<ProductReview> UpdateAsync(Guid reviewId, Guid userId, UpdateReviewRequest request,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            throw new InvalidOperationException("The repository must not be reached for invalid input.");
        }
    }

    private sealed class DuplicateReviewRepository : IReviewCreationRepository
    {
        public Task<ProductReview> CreateAsync(Guid userId, Guid productId, CreateReviewRequest request,
            DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default) =>
            throw new ReviewCreationException(ReviewCreationFailure.DuplicateReview);
    }

    private sealed class RecordingTransitionLogger : IBusinessTransitionLogger
    {
        public List<(string Aggregate, string Transition, string Previous, string Current)> Transitions { get; } = [];

        public void LogTransition(string aggregateType, string transitionName, string previousState, string currentState) =>
            Transitions.Add((aggregateType, transitionName, previousState, currentState));
    }
}
