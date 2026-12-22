namespace ECommerce.Application.Features.Auth.Login;

/// <summary>Generic credential failure to avoid revealing whether an email is registered.</summary>
public sealed class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException() : base("Email or password is invalid.") { }
}
