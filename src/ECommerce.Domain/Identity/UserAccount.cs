namespace ECommerce.Domain.Identity;

/// <summary>A registered account with an opaque password hash and normalized unique email key.</summary>
public sealed class UserAccount
{
    private UserAccount() { }

    private UserAccount(string email, string normalizedEmail, string passwordHash, DateTimeOffset createdAtUtc)
    {
        Id = Guid.NewGuid();
        Email = email;
        NormalizedEmail = normalizedEmail;
        PasswordHash = passwordHash;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string? DisplayName { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTimeOffset? EmailVerifiedAtUtc { get; private set; }
    public bool IsEmailVerified => EmailVerifiedAtUtc is not null;

    public void UpdateProfile(string displayName, string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 100 || displayName != displayName.Trim()) throw new ArgumentException("A valid display name is required.", nameof(displayName));
        if (phoneNumber?.Length > 32) throw new ArgumentException("Phone number is too long.", nameof(phoneNumber));
        DisplayName = displayName; PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
    }

    public void MarkEmailVerified(DateTimeOffset verifiedAtUtc)
    {
        if (verifiedAtUtc.Offset != TimeSpan.Zero) throw new ArgumentException("Verification time must be UTC.", nameof(verifiedAtUtc));
        EmailVerifiedAtUtc ??= verifiedAtUtc;
    }

    public static UserAccount Register(string email, string normalizedEmail, string passwordHash, DateTimeOffset createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(email) || !string.Equals(email, email.Trim(), StringComparison.Ordinal))
            throw new ArgumentException("A trimmed email address is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(normalizedEmail) || !string.Equals(normalizedEmail, email.ToUpperInvariant(), StringComparison.Ordinal))
            throw new ArgumentException("The normalized email must match the email address.", nameof(normalizedEmail));
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("A password hash is required.", nameof(passwordHash));
        if (createdAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("The account creation time must be UTC.", nameof(createdAtUtc));

        return new UserAccount(email, normalizedEmail, passwordHash, createdAtUtc);
    }
}


