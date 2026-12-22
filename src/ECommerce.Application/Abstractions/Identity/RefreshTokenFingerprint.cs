using System.Security.Cryptography;
using System.Text;

namespace ECommerce.Application.Abstractions.Identity;

/// <summary>Converts a refresh token secret to a fixed-length lookup value before persistence.</summary>
public static class RefreshTokenFingerprint
{
    public static string Compute(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new ArgumentException("A refresh token is required.", nameof(token));

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
