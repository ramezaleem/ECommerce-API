using ECommerce.API.Authorization;
using ECommerce.API.Controllers;
using ECommerce.Application.Coupons;
using ECommerce.Application.Features.Coupons.Admin;
using ECommerce.Domain.Coupons;
using Microsoft.AspNetCore.Authorization;

namespace ECommerce.ApiTests;

public sealed class CouponAdminTests
{
    [Fact]
    public async Task Creates_updates_and_deactivates_coupon_with_versioned_contract()
    {
        var repository = new FakeRepository();
        var service = new CouponAdminService(repository);
        var created = await service.CreateAsync(CreateRequest(" spring-10 "));

        Assert.Equal("SPRING-10", created.Code);
        Assert.True(created.IsActive);
        Assert.Equal(0, created.RedemptionCount);

        var updated = await service.UpdateAsync(created.Id, UpdateRequest(created.Version, "SPRING-SALE"));
        Assert.Equal("SPRING-SALE", updated.Code);
        Assert.NotEqual(created.Version, updated.Version);

        await service.DeactivateAsync(updated.Id, updated.Version);
        Assert.False((await service.GetAsync(updated.Id)).IsActive);
    }

    [Fact]
    public async Task Rejects_duplicate_codes_and_stale_versions()
    {
        var repository = new FakeRepository();
        var service = new CouponAdminService(repository);
        var first = await service.CreateAsync(CreateRequest("SAVE10"));
        await service.CreateAsync(CreateRequest("SAVE20"));

        await Assert.ThrowsAsync<CouponCodeConflictException>(() => service.CreateAsync(CreateRequest(" save10 ")));
        await Assert.ThrowsAsync<CouponConcurrencyException>(() =>
            service.UpdateAsync(first.Id, UpdateRequest(Guid.NewGuid(), "SAVE11")));
    }

    [Fact]
    public void Rejects_invalid_discount_and_date_configuration()
    {
        var validator = new CreateCouponRequestValidator();
        var valid = CreateRequest("SAVE10");

        Assert.False(validator.Validate(valid with { DiscountType = DiscountType.Percentage, DiscountValue = 100.01m }).IsValid);
        Assert.False(validator.Validate(valid with { DiscountValue = 1.001m }).IsValid);
        Assert.False(validator.Validate(valid with { ValidFromUtc = DateTimeOffset.UtcNow, ValidUntilUtc = DateTimeOffset.UtcNow.AddMinutes(-1) }).IsValid);
    }

    [Fact]
    public void Coupon_admin_endpoints_require_admin_policy()
    {
        var authorization = Assert.Single(
            typeof(AdminCouponsController).GetCustomAttributes(typeof(AuthorizeAttribute), true)
                .Cast<AuthorizeAttribute>());

        Assert.Equal(AuthorizationPolicies.Admin, authorization.Policy);
    }

    private static CreateCouponRequest CreateRequest(string code) => new(
        code,
        DiscountType.FixedAmount,
        10m,
        null,
        null,
        50m,
        100);

    private static UpdateCouponRequest UpdateRequest(Guid version, string code) => new(
        version,
        code,
        DiscountType.Percentage,
        15m,
        null,
        null,
        25m,
        200);

    private sealed class FakeRepository : ICouponAdminRepository
    {
        private readonly Dictionary<Guid, Coupon> _coupons = [];

        public Task<IReadOnlyList<Coupon>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Coupon>>(_coupons.Values.OrderBy(coupon => coupon.Code).ToArray());

        public Task<Coupon?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_coupons.GetValueOrDefault(id));

        public Task<bool> CodeExistsAsync(string normalizedCode, Guid? exceptId = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(_coupons.Values.Any(coupon => coupon.Code == normalizedCode && coupon.Id != exceptId));

        public Task AddAsync(Coupon coupon, CancellationToken cancellationToken = default)
        {
            _coupons.Add(coupon.Id, coupon);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
