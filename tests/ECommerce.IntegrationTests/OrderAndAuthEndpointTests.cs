using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.Login;
using ECommerce.Application.Features.Checkout;
using ECommerce.Domain.Catalog;
using ECommerce.Domain.Customers;
using ECommerce.Domain.Identity;
using ECommerce.Domain.Orders;
using ECommerce.Domain.Shopping;
using ECommerce.Infrastructure.Persistence;
using ECommerce.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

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
        await using var factory = new SqlServerCheckoutApiFactory();
        await factory.InitializeDatabaseAsync();
        using var client = CreateClient(factory);
        const string email = "checkout-endpoint@example.com";
        var owner = await SeedUserAsync(factory, email, Password);
        var addressId = await SeedCheckoutDataAsync(factory, owner.Id, quantity: 2, stock: 5);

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
        Assert.Equal(30m, response.Subtotal);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var persisted = await db.Orders.AsNoTracking().SingleAsync(order => order.Id == response.OrderId);
        var persistedItem = await db.OrderItems.AsNoTracking().SingleAsync(item => item.OrderId == persisted.Id);
        Assert.Equal(owner.Id, persisted.UserAccountId);
        Assert.Equal(response.OrderId, persistedItem.OrderId);
        Assert.Equal(response.Items[0].ProductId, persistedItem.ProductId);
        Assert.Equal(2, persistedItem.Quantity);
        var persistedProduct = await db.Products.AsNoTracking().SingleAsync(product => product.Id == persistedItem.ProductId);
        Assert.Equal(3, persistedProduct.StockQuantity);
        var inventoryAudit = await db.InventoryTransactions.AsNoTracking().SingleAsync(transaction => transaction.OrderId == persisted.Id);
        Assert.Equal(-2, inventoryAudit.QuantityDelta);
    }

    [Fact]
    public async Task Concurrent_checkout_requests_for_last_unit_create_one_order_and_never_overdraw_stock()
    {
        await using var factory = new SqlServerCheckoutApiFactory();
        await factory.InitializeDatabaseAsync();
        using var firstClient = CreateClient(factory);
        using var secondClient = CreateClient(factory);
        const string email = "concurrent-checkout-endpoint@example.com";
        var owner = await SeedUserAsync(factory, email, Password);
        var addressId = await SeedCheckoutDataAsync(factory, owner.Id, quantity: 1, stock: 1);
        var token = await LoginAsync(firstClient, email, Password);
        var authorization = new AuthenticationHeaderValue("Bearer", token);
        firstClient.DefaultRequestHeaders.Authorization = authorization;
        secondClient.DefaultRequestHeaders.Authorization = authorization;
        var request = new CheckoutRequest(addressId, null, null);

        var responses = await Task.WhenAll(
            firstClient.PostAsJsonAsync("/api/checkout/orders", request),
            secondClient.PostAsJsonAsync("/api/checkout/orders", request));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var rejected = Assert.Single(responses, response => response.StatusCode != HttpStatusCode.Created);
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var product = await db.Products.AsNoTracking().SingleAsync();
        Assert.Equal(0, product.StockQuantity);
        Assert.Equal(1, await db.Orders.CountAsync());
        Assert.Equal(1, await db.InventoryTransactions.CountAsync());
        Assert.Equal(-1, (await db.InventoryTransactions.AsNoTracking().SingleAsync()).QuantityDelta);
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

    private static async Task<Guid> SeedCheckoutDataAsync(ECommerceApiFactory factory, Guid ownerId, int quantity = 1, int stock = 5)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var category = Category.Create("Endpoint category", $"endpoint-category-{Guid.NewGuid():N}", null, 1);
        var product = Product.Create("Available endpoint product", $"available-endpoint-{Guid.NewGuid():N}", null,
            15m, stock, category.Id, false, Now);
        var address = Address.Create(ownerId, "Recipient", "5550100", "Street", null, "City", null, "10000", "US");
        var cart = ShoppingCart.Create(ownerId, Now);
        db.AddRange(category, product, address, cart);
        db.ShoppingCartItems.Add(ShoppingCartItem.Create(cart.Id, product.Id, quantity));
        await db.SaveChangesAsync();
        return address.Id;
    }

    private static Order CreateOrder(Guid ownerId) => Order.Create(
        ownerId,
        new OrderShippingAddressSnapshot("Recipient", "5550100", "Street", null, "City", null, "10000", "US"),
        [new OrderItemInput(Guid.NewGuid(), "Endpoint test product", 10m, 1)],
        10m, 0m, 0m, 0m, 0m, Now);

    private sealed class SqlServerCheckoutApiFactory : ECommerceApiFactory
    {
        private readonly string _databaseName;
        private readonly string _connectionString;

        public SqlServerCheckoutApiFactory() : this($"ECommerceCheckoutTests_{Guid.NewGuid():N}") { }

        private SqlServerCheckoutApiFactory(string databaseName) : base(databaseConnectionString: BuildConnectionString(databaseName))
        {
            _databaseName = databaseName;
            _connectionString = BuildConnectionString(_databaseName);
        }

        public async Task InitializeDatabaseAsync()
        {
            await using var scope = Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreatedAsync();
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
            SqlConnection.ClearAllPools();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(_connectionString).Options;
            await using var db = new ApplicationDbContext(options);
            await db.Database.EnsureDeletedAsync();
        }

        private static string BuildConnectionString(string databaseName)
        {
            var serverName = Environment.GetEnvironmentVariable("ECOMMERCE_TEST_SQLSERVER");
            if (string.IsNullOrWhiteSpace(serverName))
                throw new InvalidOperationException("Set ECOMMERCE_TEST_SQLSERVER to a SQL Server instance before running SQL Server integration tests.");

            return new SqlConnectionStringBuilder
            {
                DataSource = serverName,
                InitialCatalog = databaseName,
                IntegratedSecurity = true,
                TrustServerCertificate = true,
                Encrypt = false,
                ConnectTimeout = 5
            }.ConnectionString;
        }
    }
}
