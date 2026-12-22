using ECommerce.Application.Features.PaymentMethods;
using ECommerce.Domain.Payments;

namespace ECommerce.ApiTests;

public sealed class SavedPaymentMethodTests
{
    [Fact]
    public async Task Owner_can_add_list_and_remove_a_tokenized_payment_method()
    {
        var ownerId = Guid.NewGuid();
        var repository = new FakeRepository();
        var service = new SavedPaymentMethodService(repository, new FixedClock(new DateTimeOffset(2030, 5, 1, 0, 0, 0, TimeSpan.Zero)));

        var saved = await service.AddAsync(ownerId, ValidRequest());
        Assert.Equal("4242", saved.Last4);
        Assert.Equal("Visa", saved.Brand);
        Assert.DoesNotContain(nameof(SavedPaymentMethod.ProviderMethodReference), typeof(SavedPaymentMethodResponse).GetProperties().Select(property => property.Name));
        Assert.Single(await service.ListAsync(ownerId));

        await service.DeleteAsync(ownerId, saved.Id);
        Assert.Empty(await service.ListAsync(ownerId));
    }

    [Fact]
    public async Task Another_user_cannot_remove_a_saved_method()
    {
        var ownerId = Guid.NewGuid();
        var repository = new FakeRepository();
        var service = new SavedPaymentMethodService(repository, new FixedClock(DateTimeOffset.UtcNow));
        var saved = await service.AddAsync(ownerId, ValidRequest());

        await Assert.ThrowsAsync<SavedPaymentMethodNotFoundException>(() => service.DeleteAsync(Guid.NewGuid(), saved.Id));
        Assert.Single(await service.ListAsync(ownerId));
    }

    [Fact]
    public async Task Expired_method_is_rejected_and_raw_card_data_is_not_part_of_the_contract()
    {
        var service = new SavedPaymentMethodService(new FakeRepository(), new FixedClock(new DateTimeOffset(2030, 5, 1, 0, 0, 0, TimeSpan.Zero)));
        var expired = ValidRequest(); expired.ExpiryMonth = 4; expired.ExpiryYear = 2030;

        await Assert.ThrowsAsync<ExpiredPaymentMethodException>(() => service.AddAsync(Guid.NewGuid(), expired));
        Assert.DoesNotContain("CardNumber", typeof(SavePaymentMethodRequest).GetProperties().Select(property => property.Name));
        Assert.DoesNotContain("Cvv", typeof(SavePaymentMethodRequest).GetProperties().Select(property => property.Name));
    }

    [Fact]
    public void Payment_method_validator_rejects_malformed_last_four_and_expiry()
    {
        var request = ValidRequest(); request.Last4 = "12A4"; request.ExpiryMonth = 13;
        Assert.False(new SavePaymentMethodRequestValidator().Validate(request).IsValid);
    }

    private static SavePaymentMethodRequest ValidRequest() => new()
    {
        Provider = "ExamplePay", ProviderMethodReference = "pm_token_opaque_123", Brand = "Visa",
        Last4 = "4242", ExpiryMonth = 12, ExpiryYear = 2032
    };

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class FakeRepository : ISavedPaymentMethodRepository
    {
        private readonly List<SavedPaymentMethod> _methods = new();
        public Task<IReadOnlyList<SavedPaymentMethod>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SavedPaymentMethod>>(_methods.Where(method => method.UserAccountId == userId).ToArray());
        public Task<SavedPaymentMethod?> FindOwnedAsync(Guid methodId, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_methods.SingleOrDefault(method => method.Id == methodId && method.UserAccountId == userId));
        public Task AddAsync(SavedPaymentMethod method, CancellationToken cancellationToken = default) { _methods.Add(method); return Task.CompletedTask; }
        public Task DeleteAsync(SavedPaymentMethod method, CancellationToken cancellationToken = default) { _methods.Remove(method); return Task.CompletedTask; }
    }
}
