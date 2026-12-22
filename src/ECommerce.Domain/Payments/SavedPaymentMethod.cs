namespace ECommerce.Domain.Payments;

/// <summary>A provider-tokenized payment method. Raw card numbers and security codes are never stored.</summary>
public sealed class SavedPaymentMethod
{
    private SavedPaymentMethod() { }

    private SavedPaymentMethod(
        Guid userAccountId,
        string provider,
        string providerMethodReference,
        string brand,
        string last4,
        int expiryMonth,
        int expiryYear,
        DateTimeOffset createdAtUtc)
    {
        Id = Guid.NewGuid();
        UserAccountId = userAccountId;
        Provider = provider;
        ProviderMethodReference = providerMethodReference;
        Brand = brand;
        Last4 = last4;
        ExpiryMonth = expiryMonth;
        ExpiryYear = expiryYear;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public string Provider { get; private set; } = string.Empty;
    public string ProviderMethodReference { get; private set; } = string.Empty;
    public string Brand { get; private set; } = string.Empty;
    public string Last4 { get; private set; } = string.Empty;
    public int ExpiryMonth { get; private set; }
    public int ExpiryYear { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static SavedPaymentMethod Create(
        Guid userAccountId,
        string provider,
        string providerMethodReference,
        string brand,
        string last4,
        int expiryMonth,
        int expiryYear,
        DateTimeOffset createdAtUtc)
    {
        if (userAccountId == Guid.Empty) throw new ArgumentException("A user is required.", nameof(userAccountId));
        if (string.IsNullOrWhiteSpace(provider) || provider.Length > 40) throw new ArgumentException("A valid provider is required.", nameof(provider));
        if (string.IsNullOrWhiteSpace(providerMethodReference) || providerMethodReference.Length > 256) throw new ArgumentException("A provider tokenized method reference is required.", nameof(providerMethodReference));
        if (string.IsNullOrWhiteSpace(brand) || brand.Length > 40) throw new ArgumentException("A valid card brand is required.", nameof(brand));
        if (last4.Length != 4 || last4.Any(character => !char.IsAsciiDigit(character))) throw new ArgumentException("Only the final four digits are accepted.", nameof(last4));
        if (expiryMonth is < 1 or > 12 || expiryYear < 2000) throw new ArgumentException("A valid expiry date is required.");
        if (createdAtUtc.Offset != TimeSpan.Zero) throw new ArgumentException("Creation time must be UTC.", nameof(createdAtUtc));

        return new SavedPaymentMethod(userAccountId, provider.Trim(), providerMethodReference.Trim(), brand.Trim(), last4, expiryMonth, expiryYear, createdAtUtc);
    }
}
