namespace ECommerce.Application.Features.Auth.Register;

/// <summary>Raised for both pre-existing and concurrent duplicate email registrations.</summary>
public sealed class EmailAlreadyRegisteredException : Exception
{
    public EmailAlreadyRegisteredException() : base("An account with this email already exists.") { }
}
