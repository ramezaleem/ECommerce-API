namespace ECommerce.Application.Features.Auth.VerifyEmail;
public sealed class InvalidVerificationTokenException : Exception
{
    public InvalidVerificationTokenException() : base("Email verification token is invalid, expired, or already used.") { }
}
