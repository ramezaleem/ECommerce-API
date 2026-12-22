namespace ECommerce.Domain.Identity;

public sealed class RefreshToken
{
    private RefreshToken() { }

    private RefreshToken(Guid userAccountId, Guid familyId, string tokenHash, DateTimeOffset createdAtUtc, DateTimeOffset expiresAtUtc)
    {
        Id = Guid.NewGuid();
        UserAccountId = userAccountId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public Guid FamilyId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public static RefreshToken Create(Guid userAccountId, Guid familyId, string tokenHash, DateTimeOffset createdAtUtc, DateTimeOffset expiresAtUtc)
    {
        if (userAccountId == Guid.Empty || familyId == Guid.Empty)
            throw new ArgumentException("User and token family IDs are required.");
        if (string.IsNullOrWhiteSpace(tokenHash) || tokenHash.Length != 64)
            throw new ArgumentException("A SHA-256 token hash is required.", nameof(tokenHash));
        if (createdAtUtc.Offset != TimeSpan.Zero || expiresAtUtc.Offset != TimeSpan.Zero || expiresAtUtc <= createdAtUtc)
            throw new ArgumentException("Refresh token timestamps must be UTC and expiry must be after creation.");

        return new RefreshToken(userAccountId, familyId, tokenHash, createdAtUtc, expiresAtUtc);
    }

    public bool IsActiveAt(DateTimeOffset nowUtc) => RevokedAtUtc is null && ExpiresAtUtc > nowUtc;

    public void Rotate(DateTimeOffset nowUtc, string replacementTokenHash)
    {
        if (!IsActiveAt(nowUtc))
            throw new InvalidOperationException("Only an active refresh token can be rotated.");
        if (string.IsNullOrWhiteSpace(replacementTokenHash) || replacementTokenHash.Length != 64)
            throw new ArgumentException("A SHA-256 replacement token hash is required.", nameof(replacementTokenHash));

        RevokedAtUtc = nowUtc;
        ReplacedByTokenHash = replacementTokenHash;
    }

    public void Revoke(DateTimeOffset nowUtc)
    {
        if (!IsActiveAt(nowUtc))
            return;
        RevokedAtUtc = nowUtc;
    }
}
