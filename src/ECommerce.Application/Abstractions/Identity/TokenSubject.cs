namespace ECommerce.Application.Abstractions.Identity;

/// <summary>A minimal token subject; user IDs and role names are opaque identity values.</summary>
public sealed class TokenSubject
{
    public TokenSubject(string userId, IEnumerable<string>? roles = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("A user ID is required.", nameof(userId));

        var roleValues = (roles ?? Array.Empty<string>()).ToArray();
        if (roleValues.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Role names must not be empty.", nameof(roles));

        UserId = userId;
        Roles = Array.AsReadOnly(roleValues);
    }

    public string UserId { get; }
    public IReadOnlyList<string> Roles { get; }
}
