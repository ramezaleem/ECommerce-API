namespace ECommerce.Application.Features.Auth.Google;
public sealed class GoogleAuthRequest { public string IdToken { get; set; } = string.Empty; }
public sealed record GoogleAuthResponse(Guid UserId, string Email, string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, string RefreshToken, DateTimeOffset RefreshTokenExpiresAtUtc);
public sealed record GoogleIdentity(string Email, bool EmailVerified, string Subject);
public interface IGoogleIdTokenValidator { Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default); }
public interface IGoogleAuthService { Task<GoogleAuthResponse> AuthenticateAsync(GoogleAuthRequest request, CancellationToken cancellationToken = default); }
public sealed class InvalidGoogleTokenException : Exception { public InvalidGoogleTokenException() : base("Google identity token is invalid.") { } }
