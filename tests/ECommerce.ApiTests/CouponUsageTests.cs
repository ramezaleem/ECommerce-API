using ECommerce.Domain.Coupons;

namespace ECommerce.ApiTests;

public sealed class CouponUsageTests
{
    private static readonly DateTimeOffset UsedAt = new(2030, 6, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Records_usage_and_releases_reservation_once()
    {
        var usage = CouponUsage.Reserve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "SAVE10", 10m, UsedAt);

        Assert.Equal(CouponUsageStatus.Reserved, usage.Status);
        Assert.Equal("SAVE10", usage.CodeSnapshot);
        usage.Release(UsedAt.AddMinutes(1));

        Assert.Equal(CouponUsageStatus.Released, usage.Status);
        Assert.Equal(UsedAt.AddMinutes(1), usage.ReleasedAtUtc);
        Assert.Throws<InvalidCouponUsageTransitionException>(() => usage.Release(UsedAt.AddMinutes(2)));
    }

    [Fact]
    public void Rejects_invalid_usage_snapshot_and_time()
    {
        Assert.Throws<ArgumentException>(() => CouponUsage.Reserve(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), "SAVE10", 10m, UsedAt));
        var usage = CouponUsage.Reserve(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "SAVE10", 10m, UsedAt);

        Assert.Throws<ArgumentException>(() => usage.Release(UsedAt.AddMinutes(-1)));
    }
}
