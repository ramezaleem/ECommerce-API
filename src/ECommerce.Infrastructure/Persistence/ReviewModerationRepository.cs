using ECommerce.Application.Features.Reviews.Admin;
using ECommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class ReviewModerationRepository : IReviewModerationRepository
{
    private readonly ApplicationDbContext _db;
    public ReviewModerationRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProductReview>> ListAsync(ReviewModerationStatus? status, CancellationToken cancellationToken = default)
    {
        var query = _db.ProductReviews.AsNoTracking();
        if (status is { } selectedStatus)
            query = query.Where(review => review.ModerationStatus == selectedStatus);
        return await query.OrderBy(review => review.CreatedAtUtc).Take(200).ToListAsync(cancellationToken);
    }

    public Task<ProductReview?> FindAsync(Guid reviewId, CancellationToken cancellationToken = default) =>
        _db.ProductReviews.SingleOrDefaultAsync(review => review.Id == reviewId, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ReviewModerationException(ReviewModerationFailure.ConcurrencyConflict);
        }
    }
}
