namespace ECommerce.Application.Features.Auth.Logout;

public sealed class LogoutRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
