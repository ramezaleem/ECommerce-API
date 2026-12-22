namespace ECommerce.Application.Features.Auth.Refresh;

public sealed class RefreshRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
