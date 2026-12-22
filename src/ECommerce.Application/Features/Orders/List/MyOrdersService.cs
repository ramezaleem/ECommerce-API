using ECommerce.Domain.Orders;
using FluentValidation;

namespace ECommerce.Application.Features.Orders.List;

public sealed record GetMyOrdersQuery(int Page = 1, int PageSize = 20);

public sealed record MyOrderSummary(
    Guid OrderId,
    OrderStatus Status,
    DateTimeOffset CreatedAtUtc,
    decimal Total,
    int ItemCount);

public sealed record MyOrdersPageResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyList<MyOrderSummary> Items);

public sealed class GetMyOrdersQueryValidator : AbstractValidator<GetMyOrdersQuery>
{
    public GetMyOrdersQueryValidator()
    {
        RuleFor(query => query.Page).InclusiveBetween(1, int.MaxValue / 100);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public interface IOrderListRepository
{
    Task<(int TotalCount, IReadOnlyList<MyOrderSummary> Items)> ListForUserAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken cancellationToken = default);
}

public interface IGetMyOrdersService
{
    Task<MyOrdersPageResponse> GetAsync(
        Guid userId,
        GetMyOrdersQuery query,
        CancellationToken cancellationToken = default);
}

public sealed class GetMyOrdersService : IGetMyOrdersService
{
    private readonly IOrderListRepository _repository;

    public GetMyOrdersService(IOrderListRepository repository) => _repository = repository;

    public async Task<MyOrdersPageResponse> GetAsync(
        Guid userId,
        GetMyOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (userId == Guid.Empty) throw new ArgumentException("A user is required.", nameof(userId));
        if (query.Page < 1 || query.Page > int.MaxValue / 100 || query.PageSize is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(query), "Page must be positive and page size must be between 1 and 100.");

        var skip = checked((query.Page - 1) * query.PageSize);
        var result = await _repository.ListForUserAsync(userId, skip, query.PageSize, cancellationToken);
        var totalPages = result.TotalCount == 0
            ? 0
            : (int)Math.Ceiling(result.TotalCount / (double)query.PageSize);

        return new MyOrdersPageResponse(query.Page, query.PageSize, result.TotalCount, totalPages, result.Items);
    }
}
