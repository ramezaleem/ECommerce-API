using ECommerce.Application.Features.Reviews.Update;
using ECommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class ReviewUpdateRepository : IReviewUpdateRepository
{
    private readonly ApplicationDbContext _db;
    public ReviewUpdateRepository(ApplicationDbContext db) => _db = db;

    public async Task<ProductReview> UpdateAsync(Guid reviewId, Guid userId, UpdateReviewRequest request, CancellationToken cancellationToken = default)
    {
        var review = await _db.ProductReviews.SingleOrDefaultAsync(
            item => item.Id == reviewId && item.UserId == userId,
            cancellationToken);
        if (review is null)
            throw new ReviewUpdateException(ReviewUpdateFailure.ReviewNotFound);

        try
        {
            review.Update(request.Version, request.Rating, request.Comment);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (ProductReviewConcurrencyException)
        {
            throw new ReviewUpdateException(ReviewUpdateFailure.ConcurrencyConflict);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ReviewUpdateException(ReviewUpdateFailure.ConcurrencyConflict);
        }

        return review;
    }
}
