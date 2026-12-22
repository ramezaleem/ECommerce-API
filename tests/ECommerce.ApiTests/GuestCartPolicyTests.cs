using ECommerce.API.Authorization;
using ECommerce.API.Controllers;
using ECommerce.API.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace ECommerce.ApiTests;
public sealed class GuestCartPolicyTests
{
    [Fact]
    public async Task Cart_requires_authenticated_user_with_subject_claim()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = new string('k', 48),
            ["Jwt:Issuer"] = "test-issuer",
            ["Jwt:Audience"] = "test-audience",
            ["Jwt:ExpiryMinutes"] = "60",
            ["Jwt:RefreshTokenExpiryDays"] = "30"
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJwtAuthentication(configuration);
        using var provider = services.BuildServiceProvider();
        var policy = await provider.GetRequiredService<IAuthorizationPolicyProvider>().GetPolicyAsync(AuthorizationPolicies.CartOwner);

        Assert.NotNull(policy);
        Assert.True(policy!.Requirements.OfType<DenyAnonymousAuthorizationRequirement>().Any());
        Assert.Contains(policy.Requirements.OfType<ClaimsAuthorizationRequirement>(), requirement => requirement.ClaimType == "sub");
        var attribute = Assert.Single(typeof(CartController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(AuthorizationPolicies.CartOwner, attribute.Policy);
    }
}
