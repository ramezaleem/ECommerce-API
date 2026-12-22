namespace ECommerce.Application.Abstractions.Identity;

/// <summary>
/// Creates and verifies password hashes. Implementations own the algorithm and work-factor policy;
/// plaintext passwords and hashes must never be logged.
/// </summary>
public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}
