using ECommerce.API.Middleware;
using ECommerce.Application.Abstractions.Identity;
using ECommerce.Application.Features.Auth.Register;
using ECommerce.Domain.Identity;
using ECommerce.Infrastructure.Identity;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace ECommerce.ApiTests;

public class RegistrationTests
{
    [Fact]
    public async Task Registration_normalizes_email_hashes_password_and_returns_safe_response()
    {
        var repository = new FakeUserAccountRepository();
        var hasher = new FakePasswordHasher();
        var now = DateTimeOffset.Parse("2030-01-01T12:00:00Z");
        var verificationRepository = new FakeVerificationRepository();
        var emailSender = new FakeEmailSender();
        var service = new RegistrationService(repository, hasher, verificationRepository, emailSender, new FixedTimeProvider(now));

        var response = await service.RegisterAsync(new RegisterRequest
        {
            Email = "  Customer@Example.test ",
            Password = "correct horse 123",
            ConfirmPassword = "correct horse 123"
        });

        var saved = Assert.Single(repository.Accounts);
        Assert.Equal("Customer@Example.test", saved.Email);
        Assert.Equal("CUSTOMER@EXAMPLE.TEST", saved.NormalizedEmail);
        Assert.Equal("hash:correct horse 123", saved.PasswordHash);
        Assert.Equal(now, saved.CreatedAtUtc);
        Assert.Equal(saved.Id, response.UserId);
        Assert.Equal(saved.Email, response.Email);
        Assert.Single(verificationRepository.Tokens);
        Assert.Equal(saved.Id, verificationRepository.Tokens[0].UserAccountId);
        var message = Assert.Single(emailSender.Messages);
        var rawToken = message.TextBody![(message.TextBody!.LastIndexOf(": ", StringComparison.Ordinal) + 2)..];
        Assert.Equal(VerificationTokenFingerprint.Compute(rawToken), verificationRepository.Tokens[0].TokenHash);
        Assert.Contains(rawToken, message.TextBody!);
        Assert.DoesNotContain("Password", typeof(RegisterResponse).GetProperties().Select(property => property.Name));
    }

    [Fact]
    public async Task Existing_email_is_rejected_before_hashing_or_persisting()
    {
        var repository = new FakeUserAccountRepository { ExistingEmail = "CUSTOMER@EXAMPLE.TEST" };
        var hasher = new FakePasswordHasher();
        var service = new RegistrationService(repository, hasher, new FakeVerificationRepository(), new FakeEmailSender(), new FixedTimeProvider(DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() => service.RegisterAsync(new RegisterRequest
        {
            Email = "customer@example.test",
            Password = "correct horse 123",
            ConfirmPassword = "correct horse 123"
        }));

        Assert.False(hasher.WasCalled);
        Assert.Empty(repository.Accounts);
    }

    [Fact]
    public async Task Unique_constraint_race_is_reported_as_duplicate_registration()
    {
        var repository = new FakeUserAccountRepository { ThrowDuplicateOnAdd = true };
        var service = new RegistrationService(repository, new FakePasswordHasher(), new FakeVerificationRepository(), new FakeEmailSender(), new FixedTimeProvider(DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<EmailAlreadyRegisteredException>(() => service.RegisterAsync(new RegisterRequest
        {
            Email = "customer@example.test",
            Password = "correct horse 123",
            ConfirmPassword = "correct horse 123"
        }));
    }

    [Fact]
    public void Registration_validator_rejects_invalid_email_weak_password_and_mismatch()
    {
        var validator = new RegisterRequestValidator();
        var result = validator.Validate(new RegisterRequest
        {
            Email = "invalid-email",
            Password = "short",
            ConfirmPassword = "different"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterRequest.Email));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterRequest.Password));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterRequest.ConfirmPassword));
    }

    [Fact]
    public void User_account_email_index_is_unique_in_the_ef_model()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(local);Database=NotConnected;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        using var context = new ApplicationDbContext(options);
        var account = context.Model.FindEntityType(typeof(UserAccount));
        var emailIndex = Assert.Single(account!.GetIndexes(), index =>
            index.Properties.Any(property => property.Name == nameof(UserAccount.NormalizedEmail)));

        Assert.True(emailIndex.IsUnique);
        Assert.Equal("UX_UserAccounts_NormalizedEmail", emailIndex.GetDatabaseName());
        Assert.Contains("20260622000000_CreateUserAccounts", context.Database.GetMigrations());
    }

    [Fact]
    public void Password_hasher_stores_a_hash_and_verifies_password_without_exposing_plaintext()
    {
        var hasher = new PasswordHasher();
        const string password = "correct horse 123";

        var hash = hasher.HashPassword(password);

        Assert.NotEqual(password, hash);
        Assert.True(hasher.VerifyPassword(password, hash));
        Assert.False(hasher.VerifyPassword("wrong password", hash));
        Assert.False(hasher.VerifyPassword(password, "malformed-hash"));
    }

    [Fact]
    public async Task Duplicate_registration_is_returned_as_409_problem_details()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails();
        using var provider = services.BuildServiceProvider();
        using var responseBody = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Path = "/api/auth/register";
        context.Response.Body = responseBody;
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new EmailAlreadyRegisteredException(),
            provider.GetRequiredService<ILogger<GlobalExceptionMiddleware>>(),
            provider.GetRequiredService<IProblemDetailsService>());

        await middleware.InvokeAsync(context);

        responseBody.Position = 0;
        using var problem = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        Assert.Equal("Email already registered", problem.RootElement.GetProperty("title").GetString());
    }
    private sealed class FakeUserAccountRepository : IUserAccountRepository
    {
        public string? ExistingEmail { get; init; }
        public bool ThrowDuplicateOnAdd { get; init; }
        public List<UserAccount> Accounts { get; } = new();

        public Task<UserAccount?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(Accounts.FirstOrDefault(account => account.NormalizedEmail == normalizedEmail));

        public Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
            Task.FromResult(string.Equals(normalizedEmail, ExistingEmail, StringComparison.Ordinal));

        public Task AddAsync(UserAccount account, CancellationToken cancellationToken = default)
        {
            if (ThrowDuplicateOnAdd)
                throw new EmailAlreadyRegisteredException();
            Accounts.Add(account);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public bool WasCalled { get; private set; }
        public string HashPassword(string password)
        {
            WasCalled = true;
            return "hash:" + password;
        }
        public bool VerifyPassword(string password, string passwordHash) => passwordHash == "hash:" + password;
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
    }
    private sealed class FakeVerificationRepository : IEmailVerificationRepository
    {
        public List<EmailVerificationToken> Tokens { get; } = new();
        public Task AddAsync(EmailVerificationToken token, CancellationToken cancellationToken = default) { Tokens.Add(token); return Task.CompletedTask; }
        public Task<bool> ConsumeAsync(string tokenHash, DateTimeOffset nowUtc, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }
    private sealed class FakeEmailSender : IEmailSender
    {
        public List<EmailMessage> Messages { get; } = new();
        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default) { Messages.Add(message); return Task.CompletedTask; }
    }}






