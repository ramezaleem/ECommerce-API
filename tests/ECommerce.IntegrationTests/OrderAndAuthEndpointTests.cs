using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.Login;
using ECommerce.Application.Features.Checkout;
using ECommerce.Application.Features.Orders.Create;
using ECommerce.Domain.Catalog;
using ECommerce.Domain.Customers;
using ECommerce.Domain.Identity;
using ECommerce.Domain.Orders;
using ECommerce.Domain.Shopping;
using ECommerce.Infrastructure.Persistence;
using ECommerce.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ECommerce.IntegrationTests;

public sealed class OrderAndAuthEndpointTests
{
    private const string Password = "Test-password-123!";
    private static readonly DateTimeOffset Now = new(2032, 5, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Login_endpoint_binds_request_issues_tokens_and_rejects_bad_credentials()
    {
        await using var factory = new ECommerceApiFactory();
        using var client = CreateClient(factory);
        const string email = "login-endpoint@example.com";
        await SeedUserAsync(factory, email, Password);

        var success = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = Password });
        var response = await success.Content.ReadFromJsonAsync<LoginResponse>();
        var rejected = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = "wrong-password" });

        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        Assert.NotNull(response);
        Assert.Equal(email, response.Email);
        Assert.False(string.IsNullOrWhiteSpace(response.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(response.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
    }

    [Fact]
    public async Task Create_order_endpoint_enforces_auth_model_binding_and_resolves_checkout_dependencies()
    {
        await using var factory = new SuccessfulCheckoutApiFactory();
        using var client = CreateClient(factory);
        const string email = "checkout-endpoint@example.com";
        var owner = await SeedUserAsync(factory, email, Password);
        var addressId = await SeedCheckoutDataAsync(factory, owner.Id);

        var request = new CheckoutRequest(addressId, null, null);
        var anonymous = await client.PostAsJsonAsync("/api/checkout/orders", request);
        var token = await LoginAsync(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var malformedBody = new StringContent("{\"shippingAddressId\":\"not-a-guid\"}", System.Text.Encoding.UTF8, "application/json");
        var malformed = await client.PostAsync("/api/checkout/orders", malformedBody);
        var created = await client.PostAsJsonAsync("/api/checkout/orders", request);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, malformed.StatusCode);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var response = Assert.IsType<CheckoutResponse>(await created.Content.ReadFromJsonAsync<CheckoutResponse>());
        Assert.Single(response.Items);
        Assert.Equal(15m, response.Subtotal);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persisted = await db.Orders.AsNoTracking().SingleAsync(order => order.Id == response.OrderId);
        var persistedItem = await db.OrderItems.AsNoTracking().SingleAsync(item => item.OrderId == persisted.Id);
        Assert.Equal(owner.Id, persisted.UserAccountId);
        Assert.Equal(response.OrderId, persistedItem.OrderId);
        Assert.Equal(response.Items[0].ProductId, persistedItem.ProductId);
        Assert.Equal(1, persistedItem.Quantity);
    }

    [Fact]
    public async Task Get_my_orders_endpoint_requires_auth_and_returns_only_the_authenticated_users_orders()
    {
        await using var factory = new ECommerceApiFactory();
        using var client = CreateClient(factory);
        const string email = "orders-endpoint@example.com";
        var owner = await SeedUserAsync(factory, email, Password);
        await SeedOrdersAsync(factory, owner.Id);

        var anonymous = await client.GetAsync("/api/orders?page=1&pageSize=20");
        var token = await LoginAsync(client, email, Password);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.GetAsync("/api/orders?page=1&pageSize=20");
        var invalidPage = await client.GetAsync("/api/orders?page=0&pageSize=20");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = body.RootElement.GetProperty("items").EnumerateArray().ToArray();
        Assert.Single(items);
        Assert.Equal(1, body.RootElement.GetProperty("totalCount").GetInt32());
    }

    private static HttpClient CreateClient(ECommerceApiFactory factory) =>
        factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

    private static async Task<UserAccount> SeedUserAsync(ECommerceApiFactory factory, string email, string password)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var account = UserAccount.Register(email, email.ToUpperInvariant(), passwordHasher.HashPassword(password), Now);
        account.MarkEmailVerified(Now);
        db.UserAccounts.Add(account);
        await db.SaveChangesAsync();
        return account;
    }

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest { Email = email, Password = password });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return Assert.IsType<LoginResponse>(body).AccessToken;
    }

    private static async Task SeedOrdersAsync(ECommerceApiFactory factory, Guid ownerId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Orders.AddRange(CreateOrder(ownerId), CreateOrder(Guid.NewGuid()));
        await db.SaveChangesAsync();
    }

    private static async Task<Guid> SeedCheckoutDataAsync(ECommerceApiFactory factory, Guid ownerId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var category = Category.Create("Endpoint category", $"endpoint-category-{Guid.NewGuid():N}", null, 1);
        var product = Product.Create("Available endpoint product", $"available-endpoint-{Guid.NewGuid():N}", null,
            15m, 5, category.Id, false, Now);
        var address = Address.Create(ownerId, "Recipient", "5550100", "Street", null, "City", null, "10000", "US");
        var cart = ShoppingCart.Create(ownerId, Now);
        db.AddRange(category, product, address, cart);
        db.ShoppingCartItems.Add(ShoppingCartItem.Create(cart.Id, product.Id, 1));
        await db.SaveChangesAsync();
        return address.Id;
    }

    private static Order CreateOrder(Guid ownerId) => Order.Create(
        ownerId,
        new OrderShippingAddressSnapshot("Recipient", "5550100", "Street", null, "City", null, "10000", "US"),
        [new OrderItemInput(Guid.NewGuid(), "Endpoint test product", 10m, 1)],
        10m, 0m, 0m, 0m, 0m, Now);

    private sealed class SuccessfulCheckoutApiFactory : ECommerceApiFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IOrderCreationRepository>();
                services.AddScoped<IOrderCreationRepository, InMemoryOrderCreationRepository>();
            });
        }
    }

    private sealed class InMemoryOrderCreationRepository(ApplicationDbContext db) : IOrderCreationRepository
    {
        public async Task<Order> CreateAsync(Guid userId, Guid shippingAddressId, string? couponCode,
            DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default)
        {
            var address = await db.Addresses.AsNoTracking().SingleAsync(
                item => item.Id == shippingAddressId && item.UserAccountId == userId, cancellationToken);
            var cart = await db.ShoppingCarts.SingleAsync(item => item.UserAccountId == userId, cancellationToken);
            var lines = await (
                from cartItem in db.ShoppingCartItems.AsNoTracking()
                join product in db.Products.AsNoTracking() on cartItem.ProductId equals product.Id
                where cartItem.CartId == cart.Id
                select new { product.Id, product.Name, product.Price, cartItem.Quantity })
                .ToListAsync(cancellationToken);
            var subtotal = lines.Sum(line => line.Price * line.Quantity);
            var order = Order.Create(userId,
                new OrderShippingAddressSnapshot(address.RecipientName, address.PhoneNumber, address.AddressLine1,
                    address.AddressLine2, address.City, address.StateOrProvince, address.PostalCode, address.CountryCode),
                lines.Select(line => new OrderItemInput(line.Id, line.Name, line.Price, line.Quantity)),
                subtotal, 0m, 0m, 0m, 0m, createdAtUtc);
            db.Orders.Add(order);
            await db.SaveChangesAsync(cancellationToken);
            return order;
        }
    }
}
