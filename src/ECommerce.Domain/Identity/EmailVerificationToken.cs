namespace ECommerce.Domain.Identity;
public sealed class EmailVerificationToken
{
    private EmailVerificationToken() { }
    private EmailVerificationToken(Guid userId, string hash, DateTimeOffset created, DateTimeOffset expires) { Id=Guid.NewGuid(); UserAccountId=userId; TokenHash=hash; CreatedAtUtc=created; ExpiresAtUtc=expires; }
    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? ConsumedAtUtc { get; private set; }
    public static EmailVerificationToken Create(Guid userId, string hash, DateTimeOffset created, DateTimeOffset expires)
    { if(userId==Guid.Empty || string.IsNullOrWhiteSpace(hash)||hash.Length!=64||created.Offset!=TimeSpan.Zero||expires.Offset!=TimeSpan.Zero||expires<=created) throw new ArgumentException("Invalid email verification token data."); return new(userId,hash,created,expires); }
    public bool IsActiveAt(DateTimeOffset now)=>ConsumedAtUtc is null&&ExpiresAtUtc>now;
    public bool Consume(DateTimeOffset now){if(!IsActiveAt(now))return false;ConsumedAtUtc=now;return true;}
}
