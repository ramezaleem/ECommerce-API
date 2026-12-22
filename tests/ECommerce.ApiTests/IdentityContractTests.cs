using ECommerce.Application.Abstractions.Identity;

namespace ECommerce.ApiTests;

public class IdentityContractTests
{
    [Fact]
    public void Token_subject_copies_roles_and_accepts_a_minimal_user_id()
    {
        var sourceRoles = new[] { "Customer", "Seller" };
        var subject = new TokenSubject("user-123", sourceRoles);
        sourceRoles[0] = "ChangedOutside";

        Assert.Equal("user-123", subject.UserId);
        Assert.Equal(new[] { "Customer", "Seller" }, subject.Roles);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Token_subject_rejects_missing_user_id(string userId)
    {
        Assert.Throws<ArgumentException>(() => new TokenSubject(userId));
    }

    [Fact]
    public void Issued_token_pair_accepts_nonempty_tokens_with_utc_expiries()
    {
        var accessExpiry = DateTimeOffset.Parse("2030-01-01T12:00:00Z");
        var refreshExpiry = DateTimeOffset.Parse("2030-02-01T12:00:00Z");

        var pair = new IssuedTokenPair("access-secret", accessExpiry, "refresh-secret", refreshExpiry);

        Assert.Equal("access-secret", pair.AccessToken);
        Assert.Equal("refresh-secret", pair.RefreshToken);
        Assert.Equal(TimeSpan.Zero, pair.AccessTokenExpiresAtUtc.Offset);
        Assert.Equal(TimeSpan.Zero, pair.RefreshTokenExpiresAtUtc.Offset);
    }

    [Fact]
    public void Issued_token_pair_rejects_non_utc_expiry()
    {
        Assert.Throws<ArgumentException>(() => new IssuedTokenPair(
            "access-secret",
            new DateTimeOffset(2030, 1, 1, 12, 0, 0, TimeSpan.FromHours(2)),
            "refresh-secret",
            DateTimeOffset.Parse("2030-02-01T12:00:00Z")));
    }

    [Fact]
    public void Email_message_requires_a_recipient_subject_and_at_least_one_body()
    {
        var message = new EmailMessage("user@example.test", "Verify your account", textBody: "Verification link");

        Assert.Equal("user@example.test", message.Recipient);
        Assert.Equal("Verify your account", message.Subject);
        Assert.Equal("Verification link", message.TextBody);
        Assert.Null(message.HtmlBody);
        Assert.Throws<ArgumentException>(() => new EmailMessage("user@example.test", "Subject"));
    }
}
