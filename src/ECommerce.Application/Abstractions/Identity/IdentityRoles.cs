namespace ECommerce.Application.Abstractions.Identity;

/// <summary>Role labels emitted in access tokens. Only Customer is assigned by registration/login today.</summary>
public static class IdentityRoles
{
    public const string Customer = "Customer";
    public const string Seller = "Seller";
    public const string Admin = "Admin";
}
