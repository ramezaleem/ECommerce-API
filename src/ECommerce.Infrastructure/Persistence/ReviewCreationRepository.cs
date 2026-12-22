using ECommerce.Application.Features.Reviews.Create;
using ECommerce.Domain.Catalog;
using ECommerce.Domain.Orders;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class ReviewCreationRepository : IReviewCreationRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IVerifiedPurchaseService _verifiedPurchase;
    public ReviewCreationRepository(ApplicationDbContext db, IVerifiedPurchaseService verifiedPurchase)
    {
        _db = db;
        _verifiedPurchase = verifiedPurchase;
    }

    public async Task<ProductReview> CreateAsync(Guid userId, Guid productId, CreateReviewRequest request, DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default)
    {
        if (!await _db.Products.AnyAsync(product => product.Id == productId, cancellationToken))
            throw new ReviewCreationException(ReviewCreationFailure.ProductNotFound);

        var purchase = await _verifiedPurchase.VerifyAsync(userId, request.OrderId, productId, cancellationToken);
        if (!purchase.IsVerified)
        {
            var failure = purchase.Failure switch
            {
                VerifiedPurchaseFailure.OrderNotFound => ReviewCreationFailure.OrderNotFound,
                VerifiedPurchaseFailure.ProductNotPurchased => ReviewCreationFailure.ProductNotPurchased,
                VerifiedPurchaseFailure.OrderNotPaid => ReviewCreationFailure.OrderNotPaid,
                _ => ReviewCreationFailure.PurchaseNotVerified
            };
            throw new ReviewCreationException(failure);
        }

        var review = ProductReview.Create(productId, userId, request.OrderId, request.Rating, request.Comment, createdAtUtc);
        _db.ProductReviews.Add(review);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicateReview(exception))
        {
            throw new ReviewCreationException(ReviewCreationFailure.DuplicateReview);
        }

        return review;
    }

    private static bool IsDuplicateReview(DbUpdateException exception) =>
        exception.InnerException is Microsoft.Data.SqlClient.SqlException sqlException &&
        sqlException.Number is 2601 or 2627 &&
        sqlException.Message.Contains("UX_ProductReviews_User_Product", StringComparison.OrdinalIgnoreCase);
}
