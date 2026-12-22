using ECommerce.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Identity;

namespace ECommerce.Infrastructure.Identity;

/// <summary>
/// Password hashing adapter backed by the versioned, salted PBKDF2 format from ASP.NET Core Identity.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private static readonly object PasswordSubject = new();
    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<object> _hasher = new();

    public string HashPassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("A password is required.", nameof(password));

        return _hasher.HashPassword(PasswordSubject, password);
    }

    public bool VerifyPassword(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(passwordHash))
            return false;

        try
        {
            return _hasher.VerifyHashedPassword(PasswordSubject, passwordHash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
