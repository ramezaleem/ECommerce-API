using ECommerce.Infrastructure.Persistence;
using ECommerce.Application.Features.Notifications;
using ECommerce.Application.Features.Auth.Register;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ECommerce.IntegrationTests.Infrastructure;

public class ECommerceApiFactory(string environmentName = "Testing", string? databaseConnectionString = null) : WebApplicationFactory<ECommerce.API.Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environmentName);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "integration-test-signing-key-at-least-32-bytes",
                ["Jwt:Issuer"] = "integration-tests",
                ["Jwt:Audience"] = "integration-tests-client",
                ["Jwt:ExpiryMinutes"] = "15",
                ["Jwt:RefreshTokenExpiryDays"] = "30",
                ["ConnectionStrings:DefaultConnection"] = databaseConnectionString ?? "Server=(localdb)\\mssqllocaldb;Database=unused-integration-tests;Trusted_Connection=True"
            }));
        builder.ConfigureServices(services =>
        {
            var databaseName = databaseConnectionString is null
                ? $"ecommerce-tests-{Guid.NewGuid():N}"
                : null;
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                if (databaseConnectionString is null)
                    options.UseInMemoryDatabase(databaseName!);
                else
                    options.UseSqlServer(databaseConnectionString);
            });
            services.RemoveAll<INotificationService>();
            services.AddSingleton<INotificationService, NoOpNotificationService>();
        });
    }

    private sealed class NoOpNotificationService : INotificationService
    {
        public Task SendAsync(NotificationRequest request, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
