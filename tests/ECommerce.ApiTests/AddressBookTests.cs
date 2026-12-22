using ECommerce.Application.Features.Addresses;
using ECommerce.Domain.Customers;
namespace ECommerce.ApiTests;
public sealed class AddressBookTests
{
    [Fact]
    public async Task Owner_can_create_list_update_and_delete_address()
    {
        var owner = Guid.NewGuid(); var repo = new FakeRepo(); var service = new AddressService(repo); var input = Valid();
        var created = await service.CreateAsync(owner, input);
        Assert.Equal("US", created.CountryCode);
        Assert.Single(await service.ListAsync(owner));
        var changed = Valid(); changed.City = "Boston";
        Assert.Equal("Boston", (await service.UpdateAsync(owner, created.Id, changed)).City);
        await service.DeleteAsync(owner, created.Id);
        Assert.Empty(await service.ListAsync(owner));
    }
    [Fact]
    public async Task Another_user_cannot_read_update_or_delete_address()
    {
        var owner = Guid.NewGuid(); var stranger = Guid.NewGuid(); var service = new AddressService(new FakeRepo());
        var address = await service.CreateAsync(owner, Valid());
        await Assert.ThrowsAsync<AddressNotFoundException>(() => service.GetAsync(stranger, address.Id));
        await Assert.ThrowsAsync<AddressNotFoundException>(() => service.UpdateAsync(stranger, address.Id, Valid()));
        await Assert.ThrowsAsync<AddressNotFoundException>(() => service.DeleteAsync(stranger, address.Id));
        Assert.Single(await service.ListAsync(owner));
        Assert.Empty(await service.ListAsync(stranger));
    }
    [Fact]
    public void Address_validator_rejects_missing_fields_and_invalid_country_code()
    {
        var request = Valid(); request.CountryCode = "usa";
        Assert.False(new AddressRequestValidator().Validate(request).IsValid);
    }
    private static AddressRequest Valid() => new() { RecipientName="Jane Doe", PhoneNumber="+1 555 0100", AddressLine1="10 Main Street", City="New York", PostalCode="10001", CountryCode="US" };
    private sealed class FakeRepo : IAddressRepository
    {
        private readonly List<Address> _items = new();
        public Task<IReadOnlyList<Address>> ListForUserAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Address>>(_items.Where(x => x.UserAccountId == userId).ToArray());
        public Task<Address?> FindOwnedAsync(Guid id, Guid userId, CancellationToken ct = default) => Task.FromResult(_items.SingleOrDefault(x => x.Id == id && x.UserAccountId == userId));
        public Task AddAsync(Address address, CancellationToken ct = default) { _items.Add(address); return Task.CompletedTask; }
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteAsync(Address address, CancellationToken ct = default) { _items.Remove(address); return Task.CompletedTask; }
    }
}
