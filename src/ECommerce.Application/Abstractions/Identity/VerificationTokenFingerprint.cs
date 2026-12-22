using System.Security.Cryptography;
using System.Text;
namespace ECommerce.Application.Abstractions.Identity;
public static class VerificationTokenFingerprint
{
    public static string Compute(string token) { if(string.IsNullOrWhiteSpace(token)) throw new ArgumentException("Token required.", nameof(token)); return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))); }
}
