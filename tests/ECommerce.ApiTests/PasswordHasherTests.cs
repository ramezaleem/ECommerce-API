using ECommerce.Infrastructure.Identity;

namespace ECommerce.ApiTests;

public class PasswordHasherTests
{
    [Fact]
    public void Hashing_same_password_produces_independent_hashes_that_both_verify()
    {
        var hasher = new PasswordHasher();
        const string password = "correct horse 123";

        var firstHash = hasher.HashPassword(password);
        var secondHash = hasher.HashPassword(password);

        Assert.NotEqual(password, firstHash);
        Assert.NotEqual(firstHash, secondHash);
        Assert.True(hasher.VerifyPassword(password, firstHash));
        Assert.True(hasher.VerifyPassword(password, secondHash));
    }

    [Fact]
    public void Verification_rejects_wrong_or_empty_passwords()
    {
        var hasher = new PasswordHasher();
        var passwordHash = hasher.HashPassword("correct horse 123");

        Assert.False(hasher.VerifyPassword("wrong password", passwordHash));
        Assert.False(hasher.VerifyPassword(string.Empty, passwordHash));
        Assert.False(hasher.VerifyPassword("correct horse 123", string.Empty));
        Assert.False(hasher.VerifyPassword("correct horse 123", null!));
    }

    [Theory]
    [InlineData("")]
    public void Hashing_rejects_missing_password(string password)
    {
        var hasher = new PasswordHasher();

        Assert.Throws<ArgumentException>(() => hasher.HashPassword(password));
    }

    [Fact]
    public void Verification_returns_false_for_malformed_hash()
    {
        var hasher = new PasswordHasher();

        Assert.False(hasher.VerifyPassword("correct horse 123", "not-a-valid-identity-hash"));
        Assert.False(hasher.VerifyPassword("correct horse 123", "AAAA"));
    }
}


