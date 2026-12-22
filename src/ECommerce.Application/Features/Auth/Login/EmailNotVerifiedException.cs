namespace ECommerce.Application.Features.Auth.Login;
public sealed class EmailNotVerifiedException : Exception
{ public EmailNotVerifiedException() : base("Verify your email before logging in.") { } }
