namespace ECommerce.Domain.Customers;
public sealed class Address
{
    private Address() { }
    private Address(Guid userId, string recipientName, string phoneNumber, string addressLine1, string? addressLine2, string city, string? stateOrProvince, string postalCode, string countryCode)
    { Id = Guid.NewGuid(); UserAccountId = userId; RecipientName = recipientName; PhoneNumber = phoneNumber; AddressLine1 = addressLine1; AddressLine2 = addressLine2; City = city; StateOrProvince = stateOrProvince; PostalCode = postalCode; CountryCode = countryCode; }
    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public string RecipientName { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public string AddressLine1 { get; private set; } = string.Empty;
    public string? AddressLine2 { get; private set; }
    public string City { get; private set; } = string.Empty;
    public string? StateOrProvince { get; private set; }
    public string PostalCode { get; private set; } = string.Empty;
    public string CountryCode { get; private set; } = string.Empty;
    public static Address Create(Guid userId, string recipientName, string phoneNumber, string line1, string? line2, string city, string? state, string postalCode, string countryCode)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A user is required.", nameof(userId));
        var value = new Address(userId, recipientName.Trim(), phoneNumber.Trim(), line1.Trim(), Normalize(line2), city.Trim(), Normalize(state), postalCode.Trim(), countryCode.Trim().ToUpperInvariant());
        return value;
    }
    public void Update(string recipientName, string phoneNumber, string line1, string? line2, string city, string? state, string postalCode, string countryCode)
    { RecipientName = recipientName.Trim(); PhoneNumber = phoneNumber.Trim(); AddressLine1 = line1.Trim(); AddressLine2 = Normalize(line2); City = city.Trim(); StateOrProvince = Normalize(state); PostalCode = postalCode.Trim(); CountryCode = countryCode.Trim().ToUpperInvariant(); }
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
