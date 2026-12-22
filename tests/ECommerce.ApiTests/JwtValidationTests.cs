using System.Net.Http.Headers;
using System.Security.Claims;
using ECommerce.API.Extensions;
using ECommerce.API.Authorization;
using ECommerce.Application.Abstractions.Identity;
using ECommerce.Infrastructure.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ECommerce.ApiTests;

public class JwtValidationTests
{
    private const string SigningKey = "0123456789abcdef0123456789abcdef";
    private const string Issuer = "ecommerce-api";
    private const string Audience = "ecommerce-clients";

    [Fact]
    public async Task Valid_access_token_is_accepted_and_refresh_token_is_rejected()
    {
        await using var app = await CreateTestApp();
        using var client = app.GetTestClient();
        var tokens = CreateTokenService().CreateTokenPair(new TokenSubject("user-42"));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var accessResponse = await client.GetAsync("/private");
        Assert.Equal(System.Net.HttpStatusCode.OK, accessResponse.StatusCode);
        Assert.Equal("user-42", await accessResponse.Content.ReadAsStringAsync());

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.RefreshToken);
        var refreshResponse = await client.GetAsync("/private");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task Token_signed_for_wrong_audience_is_rejected()
    {
        await using var app = await CreateTestApp();
        using var client = app.GetTestClient();
        var wrongAudienceToken = new JwtTokenService(
            Options.Create(new JwtOptions { Key = SigningKey, Issuer = Issuer, Audience = "other-client", ExpiryMinutes = 15 }),
            TimeProvider.System).CreateTokenPair(new TokenSubject("user-42")).AccessToken;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", wrongAudienceToken);
        var response = await client.GetAsync("/private");

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void Missing_jwt_signing_configuration_fails_options_validation()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>()).Build();
        var services = new ServiceCollection();
        services.AddJwtAuthentication(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<JwtOptions>>().Value);
    }

    [Fact]
    public async Task Expired_access_token_is_rejected()
    {
        await using var app = await CreateTestApp();
        using var client = app.GetTestClient();
        var expiredToken = new JwtTokenService(
            Options.Create(new JwtOptions
            {
                Key = SigningKey,
                Issuer = Issuer,
                Audience = Audience,
                ExpiryMinutes = 15,
                RefreshTokenExpiryDays = 30
            }),
            new FixedTimeProvider(DateTimeOffset.UtcNow.AddDays(-1)))
            .CreateTokenPair(new TokenSubject("user-42")).AccessToken;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", expiredToken);
        var response = await client.GetAsync("/private");

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, response.StatusCode);
    }
    [Fact]
    public async Task Roles_and_policies_allow_customers_and_deny_admin_access()
    {
        await using var app = await CreateTestApp();
        using var client = app.GetTestClient();
        var customerToken = CreateTokenService().CreateTokenPair(new TokenSubject("customer-1", new[] { IdentityRoles.Customer })).AccessToken;
        var adminToken = CreateTokenService().CreateTokenPair(new TokenSubject("admin-1", new[] { IdentityRoles.Admin })).AccessToken;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync("/customer")).StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, (await client.GetAsync("/admin")).StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync("/admin")).StatusCode);
    }
    private static JwtTokenService CreateTokenService() => new(
        Options.Create(new JwtOptions
        {
            Key = SigningKey,
            Issuer = Issuer,
            Audience = Audience,
            ExpiryMinutes = 15,
            RefreshTokenExpiryDays = 30
        }),
        TimeProvider.System);

    private static async Task<WebApplication> CreateTestApp()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = SigningKey,
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience,
            ["Jwt:ExpiryMinutes"] = "15",
            ["Jwt:RefreshTokenExpiryDays"] = "30"
        });
        builder.Services.AddJwtAuthentication(builder.Configuration);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/customer", () => Results.Ok()).RequireAuthorization(AuthorizationPolicies.Customer);
        app.MapGet("/admin", () => Results.Ok()).RequireAuthorization(AuthorizationPolicies.Admin);
        app.MapGet("/private", (ClaimsPrincipal principal) => Results.Text(principal.FindFirst("sub")?.Value ?? string.Empty))
            .RequireAuthorization();
        await app.StartAsync();
        return app;
    }
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }}



