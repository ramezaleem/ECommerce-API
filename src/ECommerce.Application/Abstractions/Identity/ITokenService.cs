namespace ECommerce.Application.Abstractions.Identity;

/// <summary>
/// Issues access and refresh tokens for an authenticated subject. Implementations own signing keys,
/// algorithms, audiences, and expiry policy; token values must be treated as secrets.
/// </summary>
public interface ITokenService
{
    IssuedTokenPair CreateTokenPair(TokenSubject subject);
}
