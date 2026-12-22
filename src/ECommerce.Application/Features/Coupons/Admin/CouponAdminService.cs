using ECommerce.Application.Coupons;
using ECommerce.Domain.Coupons;
using FluentValidation;

namespace ECommerce.Application.Features.Coupons.Admin;

public sealed record CreateCouponRequest(
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    DateTimeOffset? ValidFromUtc,
    DateTimeOffset? ValidUntilUtc,
    decimal MinimumOrderSubtotal,
    int? MaximumRedemptions);

public sealed record UpdateCouponRequest(
    Guid Version,
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    DateTimeOffset? ValidFromUtc,
    DateTimeOffset? ValidUntilUtc,
    decimal MinimumOrderSubtotal,
    int? MaximumRedemptions);

public sealed record DeactivateCouponRequest(Guid Version);

public sealed record CouponAdminResponse(
    Guid Id,
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    DateTimeOffset? ValidFromUtc,
    DateTimeOffset? ValidUntilUtc,
    decimal MinimumOrderSubtotal,
    int? MaximumRedemptions,
    int RedemptionCount,
    bool IsActive,
    Guid Version);

public sealed class CreateCouponRequestValidator : AbstractValidator<CreateCouponRequest>
{
    public CreateCouponRequestValidator() => CouponRequestRules.Add(
        this,
        request => request.Code,
        request => request.DiscountType,
        request => request.DiscountValue,
        request => request.ValidFromUtc,
        request => request.ValidUntilUtc,
        request => request.MinimumOrderSubtotal,
        request => request.MaximumRedemptions);
}

public sealed class UpdateCouponRequestValidator : AbstractValidator<UpdateCouponRequest>
{
    public UpdateCouponRequestValidator()
    {
        RuleFor(request => request.Version).NotEmpty();
        CouponRequestRules.Add(
            this,
            request => request.Code,
            request => request.DiscountType,
            request => request.DiscountValue,
            request => request.ValidFromUtc,
            request => request.ValidUntilUtc,
            request => request.MinimumOrderSubtotal,
            request => request.MaximumRedemptions);
    }
}

public sealed class DeactivateCouponRequestValidator : AbstractValidator<DeactivateCouponRequest>
{
    public DeactivateCouponRequestValidator() => RuleFor(request => request.Version).NotEmpty();
}

internal static class CouponRequestRules
{
    public static void Add<T>(
        AbstractValidator<T> validator,
        System.Linq.Expressions.Expression<Func<T, string>> code,
        System.Linq.Expressions.Expression<Func<T, DiscountType>> discountType,
        System.Linq.Expressions.Expression<Func<T, decimal>> discountValue,
        System.Linq.Expressions.Expression<Func<T, DateTimeOffset?>> validFrom,
        System.Linq.Expressions.Expression<Func<T, DateTimeOffset?>> validUntil,
        System.Linq.Expressions.Expression<Func<T, decimal>> minimumSubtotal,
        System.Linq.Expressions.Expression<Func<T, int?>> maximumRedemptions)
    {
        validator.RuleFor(code).NotEmpty().Length(3, 64).Matches("^[A-Za-z0-9-]+$");
        validator.RuleFor(discountType).IsInEnum();
        validator.RuleFor(discountValue).InclusiveBetween(0.01m, 999_999_999_999_999_999.99m)
            .Must(value => decimal.Round(value, 2) == value).WithMessage("Discount value supports at most two decimal places.")
            .Must((request, value) =>
        {
            var type = discountType.Compile()(request);
            return type != DiscountType.Percentage || value <= 100m;
        }).WithMessage("Percentage discount cannot exceed 100.");
        validator.RuleFor(validFrom).Must(value => value is null || value.Value.Offset == TimeSpan.Zero);
        validator.RuleFor(validUntil).Must(value => value is null || value.Value.Offset == TimeSpan.Zero);
        validator.RuleFor(minimumSubtotal).InclusiveBetween(0m, 999_999_999_999_999_999.99m)
            .Must(value => decimal.Round(value, 2) == value)
            .WithMessage("Minimum subtotal supports at most two decimal places.");
        validator.RuleFor(maximumRedemptions).Must(value => value is null || value > 0);
        validator.RuleFor(validUntil).Must((request, until) =>
        {
            var from = validFrom.Compile()(request);
            return from is null || until is null || until > from;
        }).WithMessage("Coupon end time must be after its start time.");
    }
}

public interface ICouponAdminRepository
{
    Task<IReadOnlyList<Coupon>> ListAsync(CancellationToken cancellationToken = default);
    Task<Coupon?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string normalizedCode, Guid? exceptId = null, CancellationToken cancellationToken = default);
    Task AddAsync(Coupon coupon, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public sealed class CouponNotFoundException : Exception
{
    public CouponNotFoundException() : base("Coupon was not found.") { }
}

public sealed class CouponCodeConflictException : Exception
{
    public CouponCodeConflictException() : base("Coupon code already exists.") { }
}

public interface ICouponAdminService
{
    Task<IReadOnlyList<CouponAdminResponse>> ListAsync(CancellationToken cancellationToken = default);
    Task<CouponAdminResponse> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CouponAdminResponse> CreateAsync(CreateCouponRequest request, CancellationToken cancellationToken = default);
    Task<CouponAdminResponse> UpdateAsync(Guid id, UpdateCouponRequest request, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, Guid version, CancellationToken cancellationToken = default);
}

public sealed class CouponAdminService : ICouponAdminService
{
    private readonly ICouponAdminRepository _repository;

    public CouponAdminService(ICouponAdminRepository repository) => _repository = repository;

    public async Task<IReadOnlyList<CouponAdminResponse>> ListAsync(CancellationToken cancellationToken = default) =>
        (await _repository.ListAsync(cancellationToken)).Select(Map).ToArray();

    public async Task<CouponAdminResponse> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Map(await _repository.FindByIdAsync(id, cancellationToken) ?? throw new CouponNotFoundException());

    public async Task<CouponAdminResponse> CreateAsync(CreateCouponRequest request, CancellationToken cancellationToken = default)
    {
        var normalizedCode = NormalizeCode(request.Code);
        if (await _repository.CodeExistsAsync(normalizedCode, cancellationToken: cancellationToken))
            throw new CouponCodeConflictException();

        var coupon = Coupon.Create(
            request.Code,
            ToDomainKind(request.DiscountType),
            request.DiscountValue,
            request.ValidFromUtc,
            request.ValidUntilUtc,
            request.MinimumOrderSubtotal,
            request.MaximumRedemptions);
        await _repository.AddAsync(coupon, cancellationToken);
        return Map(coupon);
    }

    public async Task<CouponAdminResponse> UpdateAsync(Guid id, UpdateCouponRequest request, CancellationToken cancellationToken = default)
    {
        var coupon = await _repository.FindByIdAsync(id, cancellationToken) ?? throw new CouponNotFoundException();
        var normalizedCode = NormalizeCode(request.Code);
        if (await _repository.CodeExistsAsync(normalizedCode, id, cancellationToken))
            throw new CouponCodeConflictException();

        coupon.Update(
            request.Version,
            request.Code,
            ToDomainKind(request.DiscountType),
            request.DiscountValue,
            request.ValidFromUtc,
            request.ValidUntilUtc,
            request.MinimumOrderSubtotal,
            request.MaximumRedemptions);
        await _repository.SaveChangesAsync(cancellationToken);
        return Map(coupon);
    }

    public async Task DeactivateAsync(Guid id, Guid version, CancellationToken cancellationToken = default)
    {
        var coupon = await _repository.FindByIdAsync(id, cancellationToken) ?? throw new CouponNotFoundException();
        coupon.Deactivate(version);
        await _repository.SaveChangesAsync(cancellationToken);
    }

    private static CouponDiscountKind ToDomainKind(DiscountType type) => type switch
    {
        DiscountType.FixedAmount => CouponDiscountKind.FixedAmount,
        DiscountType.Percentage => CouponDiscountKind.Percentage,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private static CouponAdminResponse Map(Coupon coupon) => new(
        coupon.Id,
        coupon.Code,
        coupon.DiscountKind == CouponDiscountKind.FixedAmount ? DiscountType.FixedAmount : DiscountType.Percentage,
        coupon.DiscountValue,
        coupon.ValidFromUtc,
        coupon.ValidUntilUtc,
        coupon.MinimumOrderSubtotal,
        coupon.MaximumRedemptions,
        coupon.RedemptionCount,
        coupon.IsActive,
        coupon.Version);
}
