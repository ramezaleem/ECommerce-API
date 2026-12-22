using ECommerce.Application.Features.Orders.List;
using ECommerce.Domain.Orders;

namespace ECommerce.ApiTests;

public sealed class MyOrdersTests
{
    [Fact]
    public async Task Returns_only_repository_page_with_pagination_metadata()
    {
        var userId = Guid.NewGuid();
        var item = new MyOrderSummary(Guid.NewGuid(), OrderStatus.Confirmed,
            new DateTimeOffset(2030, 10, 1, 12, 0, 0, TimeSpan.Zero), 49m, 2);
        var repository = new FakeRepository(21, [item]);
        var service = new GetMyOrdersService(repository);

        var result = await service.GetAsync(userId, new GetMyOrdersQuery(2, 10));

        Assert.Equal(userId, repository.UserId);
        Assert.Equal(10, repository.Skip);
        Assert.Equal(10, repository.Take);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(21, result.TotalCount);
        Assert.Equal(item, Assert.Single(result.Items));
    }

    [Fact]
    public async Task Returns_empty_page_and_rejects_invalid_page_or_user()
    {
        var repository = new FakeRepository(0, []);
        var service = new GetMyOrdersService(repository);

        var empty = await service.GetAsync(Guid.NewGuid(), new GetMyOrdersQuery());

        Assert.Empty(empty.Items);
        Assert.Equal(0, empty.TotalPages);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.GetAsync(Guid.NewGuid(), new GetMyOrdersQuery(0, 20)));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.GetAsync(Guid.Empty, new GetMyOrdersQuery()));
    }

    [Fact]
    public void Query_validator_bounds_page_size()
    {
        var validator = new GetMyOrdersQueryValidator();

        Assert.True(validator.Validate(new GetMyOrdersQuery(1, 100)).IsValid);
        Assert.False(validator.Validate(new GetMyOrdersQuery(1, 101)).IsValid);
        Assert.False(validator.Validate(new GetMyOrdersQuery(0, 20)).IsValid);
    }

    private sealed class FakeRepository(int totalCount, IReadOnlyList<MyOrderSummary> items) : IOrderListRepository
    {
        public Guid UserId { get; private set; }
        public int Skip { get; private set; }
        public int Take { get; private set; }

        public Task<(int TotalCount, IReadOnlyList<MyOrderSummary> Items)> ListForUserAsync(
            Guid userId,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            UserId = userId;
            Skip = skip;
            Take = take;
            return Task.FromResult((totalCount, items));
        }
    }
}
