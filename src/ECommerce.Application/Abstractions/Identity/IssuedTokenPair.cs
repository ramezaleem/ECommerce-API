namespace ECommerce.Application.Abstractions.Identity;

/// <summary>Opaque token values and their UTC expiry instants. Never write token values to logs.</summary>
public sealed class IssuedTokenPair
{
    public IssuedTokenPair(
        string accessToken,
        DateTimeOffset accessTokenExpiresAtUtc,
        string refreshToken,
        DateTimeOffset refreshTokenExpiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
            throw new ArgumentException("An access token is required.", nameof(accessToken));
        if (string.IsNullOrWhiteSpace(refreshToken))
            throw new ArgumentException("A refresh token is required.", nameof(refreshToken));
        if (accessTokenExpiresAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("The access token expiry must be UTC.", nameof(accessTokenExpiresAtUtc));
        if (refreshTokenExpiresAtUtc.Offset != TimeSpan.Zero)
            throw new ArgumentException("The refresh token expiry must be UTC.", nameof(refreshTokenExpiresAtUtc));

        AccessToken = accessToken;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        RefreshToken = refreshToken;
        RefreshTokenExpiresAtUtc = refreshTokenExpiresAtUtc;
    }

    public string AccessToken { get; }
    public DateTimeOffset AccessTokenExpiresAtUtc { get; }
    public string RefreshToken { get; }
    public DateTimeOffset RefreshTokenExpiresAtUtc { get; }
}
