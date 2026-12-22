namespace ECommerce.API.Authorization;

public static class AuthorizationPolicies
{
    public const string Customer = "CustomerOnly";
    public const string CartOwner = "AuthenticatedCartOwner";
    public const string Seller = "SellerOnly";
    public const string Admin = "AdminOnly";
    public const string SellerOrAdmin = "SellerOrAdmin";
}
