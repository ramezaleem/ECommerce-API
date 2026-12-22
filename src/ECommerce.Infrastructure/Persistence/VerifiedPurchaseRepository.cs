using ECommerce.Application.Features.Reviews.Create;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence;

public sealed class VerifiedPurchaseRepository : IVerifiedPurchaseRepository
{
    private readonly ApplicationDbContext _db;
    public VerifiedPurchaseRepository(ApplicationDbContext db) => _db = db;

    public Task<VerifiedPurchaseEvidence?> FindEvidenceAsync(Guid userId, Guid orderId, Guid productId, CancellationToken cancellationToken = default) =>
        _db.Orders
            .AsNoTracking()
            .Where(order => order.Id == orderId && order.UserAccountId == userId)
            .Select(order => new VerifiedPurchaseEvidence(
                order.Status,
                order.Items.Any(item => item.ProductId == productId)))
            .SingleOrDefaultAsync(cancellationToken);
}
