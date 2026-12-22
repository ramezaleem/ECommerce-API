using System.IdentityModel.Tokens.Jwt;
using System.Text;
using ECommerce.Infrastructure.Identity;
using ECommerce.API.Authorization;
using ECommerce.Application.Abstractions.Identity;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace ECommerce.API.Extensions;

public static class AuthenticationServiceExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection(JwtOptions.SectionName);
        services.AddOptions<JwtOptions>()
            .Bind(jwtSection)
            .Validate(options => Encoding.UTF8.GetByteCount(options.Key ?? string.Empty) >= 32,
                "Jwt:Key must be configured with at least 32 UTF-8 bytes.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer), "Jwt:Issuer is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Audience), "Jwt:Audience is required.")
            .Validate(options => options.ExpiryMinutes is > 0 and <= 1440, "Jwt:ExpiryMinutes must be between 1 and 1440.")
            .Validate(options => options.RefreshTokenExpiryDays is > 0 and <= 365,
                "Jwt:RefreshTokenExpiryDays must be between 1 and 365.")
            .ValidateOnStart();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.SaveToken = false;
                options.IncludeErrorDetails = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Key"] ?? string.Empty)),
                    RequireSignedTokens = true,
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    ValidateIssuer = true,
                    ValidIssuer = jwtSection["Issuer"],
                    ValidateAudience = true,
                    ValidAudience = jwtSection["Audience"],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    RoleClaimType = ClaimTypes.Role
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        if (!string.Equals(
                                context.Principal?.FindFirst("token_use")?.Value,
                                "access",
                                StringComparison.Ordinal))
                        {
                            context.Fail("A valid access token is required.");
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.Customer, policy => policy.RequireAuthenticatedUser().RequireRole(IdentityRoles.Customer));
            options.AddPolicy(AuthorizationPolicies.CartOwner, policy => policy.RequireAuthenticatedUser().RequireClaim("sub"));
            options.AddPolicy(AuthorizationPolicies.Seller, policy => policy.RequireAuthenticatedUser().RequireRole(IdentityRoles.Seller));
            options.AddPolicy(AuthorizationPolicies.Admin, policy => policy.RequireAuthenticatedUser().RequireRole(IdentityRoles.Admin));
            options.AddPolicy(AuthorizationPolicies.SellerOrAdmin, policy => policy.RequireAuthenticatedUser().RequireRole(IdentityRoles.Seller, IdentityRoles.Admin));
        });
        return services;
    }
}

