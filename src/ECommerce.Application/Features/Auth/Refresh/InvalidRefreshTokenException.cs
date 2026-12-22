namespace ECommerce.Application.Features.Auth.Refresh;

public sealed class InvalidRefreshTokenException : Exception
{
    public InvalidRefreshTokenException() : base("Refresh token is invalid, expired, or revoked.") { }
}
