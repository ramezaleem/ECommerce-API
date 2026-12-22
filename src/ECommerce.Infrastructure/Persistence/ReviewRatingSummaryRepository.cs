using ECommerce.Application.Features.Reviews.Summary;
using ECommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class ReviewRatingSummaryRepository : IReviewRatingSummaryRepository
{
    private readonly ApplicationDbContext _db;
    public ReviewRatingSummaryRepository(ApplicationDbContext db) => _db = db;

    public Task<bool> IsActiveProductAsync(Guid productId, CancellationToken cancellationToken = default) =>
        (from product in _db.Products.AsNoTracking()
         join category in _db.Categories.AsNoTracking() on product.CategoryId equals category.Id
         where product.Id == productId && product.IsActive && category.IsActive
         select product.Id).AnyAsync(cancellationToken);

    public async Task<ReviewRatingAggregate> GetApprovedAggregateAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var aggregate = await _db.ProductReviews.AsNoTracking()
            .Where(review => review.ProductId == productId && review.ModerationStatus == ReviewModerationStatus.Approved)
            .GroupBy(_ => 1)
            .Select(group => new ReviewRatingAggregate(group.Count(), group.Sum(review => review.Rating)))
            .SingleOrDefaultAsync(cancellationToken);
        return aggregate ?? new ReviewRatingAggregate(0, 0);
    }
}
