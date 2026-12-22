using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ECommerce.Application.Features.Auth.Google;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
namespace ECommerce.Infrastructure.Identity;
public sealed class GoogleIdTokenValidator : IGoogleIdTokenValidator
{
    private const string Issuer = "https://accounts.google.com";
    private readonly string _clientId;
    private readonly IConfigurationManager<OpenIdConnectConfiguration> _configuration;
    public GoogleIdTokenValidator(IConfiguration configuration)
    {
        _clientId = configuration["Google:ClientId"] ?? string.Empty;
        _configuration = new ConfigurationManager<OpenIdConnectConfiguration>("https://accounts.google.com/.well-known/openid-configuration", new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever { RequireHttps = true });
    }
    public async Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_clientId) || string.IsNullOrWhiteSpace(idToken)) return null;
        try
        {
            var config = await _configuration.GetConfigurationAsync(cancellationToken);
            var principal = new JwtSecurityTokenHandler().ValidateToken(idToken, new TokenValidationParameters { ValidateIssuerSigningKey = true, IssuerSigningKeys = config.SigningKeys, ValidateIssuer = true, ValidIssuers = new[] { Issuer, "accounts.google.com" }, ValidateAudience = true, ValidAudience = _clientId, ValidateLifetime = true, RequireExpirationTime = true, RequireSignedTokens = true, ClockSkew = TimeSpan.FromMinutes(2) }, out _);
            var email = principal.FindFirst("email")?.Value;
            var verified = string.Equals(principal.FindFirst("email_verified")?.Value, "true", StringComparison.OrdinalIgnoreCase);
            var subject = principal.FindFirst("sub")?.Value;
            return string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(subject) || !verified ? null : new GoogleIdentity(email, true, subject);
        }
        catch (Exception exception) when (exception is SecurityTokenException or InvalidOperationException or HttpRequestException or TaskCanceledException) { return null; }
    }
}
