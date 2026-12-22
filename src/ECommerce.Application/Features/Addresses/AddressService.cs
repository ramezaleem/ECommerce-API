using ECommerce.Domain.Customers;
namespace ECommerce.Application.Features.Addresses;
public interface IAddressRepository
{
    Task<IReadOnlyList<Address>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Address?> FindOwnedAsync(Guid addressId, Guid userId, CancellationToken cancellationToken = default);
    Task AddAsync(Address address, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(Address address, CancellationToken cancellationToken = default);
}
public sealed class AddressNotFoundException : Exception { public AddressNotFoundException() : base("Address was not found.") { } }
public interface IAddressService
{
    Task<IReadOnlyList<AddressResponse>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<AddressResponse> GetAsync(Guid userId, Guid addressId, CancellationToken cancellationToken = default);
    Task<AddressResponse> CreateAsync(Guid userId, AddressRequest request, CancellationToken cancellationToken = default);
    Task<AddressResponse> UpdateAsync(Guid userId, Guid addressId, AddressRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid userId, Guid addressId, CancellationToken cancellationToken = default);
}
public sealed class AddressService : IAddressService
{
    private readonly IAddressRepository _repository;
    public AddressService(IAddressRepository repository) => _repository = repository;
    public async Task<IReadOnlyList<AddressResponse>> ListAsync(Guid userId, CancellationToken ct = default) => (await _repository.ListForUserAsync(userId, ct)).Select(ToResponse).ToArray();
    public async Task<AddressResponse> GetAsync(Guid userId, Guid addressId, CancellationToken ct = default) => ToResponse(await GetOwned(userId, addressId, ct));
    public async Task<AddressResponse> CreateAsync(Guid userId, AddressRequest request, CancellationToken ct = default)
    {
        var address = Address.Create(userId, request.RecipientName, request.PhoneNumber, request.AddressLine1, request.AddressLine2, request.City, request.StateOrProvince, request.PostalCode, request.CountryCode);
        await _repository.AddAsync(address, ct); return ToResponse(address);
    }
    public async Task<AddressResponse> UpdateAsync(Guid userId, Guid addressId, AddressRequest request, CancellationToken ct = default)
    {
        var address = await GetOwned(userId, addressId, ct);
        address.Update(request.RecipientName, request.PhoneNumber, request.AddressLine1, request.AddressLine2, request.City, request.StateOrProvince, request.PostalCode, request.CountryCode);
        await _repository.SaveChangesAsync(ct); return ToResponse(address);
    }
    public async Task DeleteAsync(Guid userId, Guid addressId, CancellationToken ct = default) => await _repository.DeleteAsync(await GetOwned(userId, addressId, ct), ct);
    private async Task<Address> GetOwned(Guid userId, Guid addressId, CancellationToken ct) => await _repository.FindOwnedAsync(addressId, userId, ct) ?? throw new AddressNotFoundException();
    private static AddressResponse ToResponse(Address a) => new(a.Id, a.RecipientName, a.PhoneNumber, a.AddressLine1, a.AddressLine2, a.City, a.StateOrProvince, a.PostalCode, a.CountryCode);
}
