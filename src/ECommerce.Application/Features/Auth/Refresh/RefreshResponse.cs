namespace ECommerce.Application.Features.Auth.Refresh;

public sealed record RefreshResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);
