using ECommerce.API.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace ECommerce.ApiTests;

public class ProblemDetailsResponseTests
{
    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task Status_code_pages_write_problem_details_for_empty_error_responses(int statusCode)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context => context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        });
        using var provider = services.BuildServiceProvider();

        var app = new ApplicationBuilder(provider);
        app.UseStatusCodePages();
        app.Run(context =>
        {
            context.Response.StatusCode = statusCode;
            return Task.CompletedTask;
        });

        using var responseBody = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestServices = provider
        };
        context.Request.Path = "/missing-resource";
        context.Response.Body = responseBody;

        await app.Build()(context);

        responseBody.Position = 0;
        using var problem = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal(statusCode, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("/missing-resource", problem.RootElement.GetProperty("instance").GetString());
        Assert.Equal("application/problem+json", context.Response.ContentType);
    }

    [Theory]
    [InlineData(409, "Conflict", "The order is already completed.")]
    [InlineData(422, "Unprocessable Entity", "The requested quantity is unavailable.")]
    public async Task Expected_api_failures_return_their_safe_problem(int statusCode, string title, string detail)
    {
        var (provider, problemDetailsService) = CreateServices();
        using (provider)
        using (var responseBody = new MemoryStream())
        {
            var context = CreateContext(provider, responseBody);
            var middleware = new GlobalExceptionMiddleware(
                _ => throw new ApiProblemException(statusCode, title, detail),
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<GlobalExceptionMiddleware>>(),
                problemDetailsService);

            await middleware.InvokeAsync(context);

            responseBody.Position = 0;
            using var problem = await JsonDocument.ParseAsync(responseBody);
            Assert.Equal(statusCode, context.Response.StatusCode);
            Assert.Equal(title, problem.RootElement.GetProperty("title").GetString());
            Assert.Equal(detail, problem.RootElement.GetProperty("detail").GetString());
        }
    }

    [Fact]
    public async Task Unexpected_failures_return_generic_500_without_leaking_exception_details()
    {
        var (provider, problemDetailsService) = CreateServices();
        using (provider)
        using (var responseBody = new MemoryStream())
        {
            var context = CreateContext(provider, responseBody);
            var middleware = new GlobalExceptionMiddleware(
                _ => throw new InvalidOperationException("database password leaked"),
                provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<GlobalExceptionMiddleware>>(),
                problemDetailsService);

            await middleware.InvokeAsync(context);

            responseBody.Position = 0;
            using var problem = await JsonDocument.ParseAsync(responseBody);
            Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
            Assert.Equal("An unexpected error occurred.", problem.RootElement.GetProperty("title").GetString());
            var payload = System.Text.Encoding.UTF8.GetString(responseBody.ToArray());
            Assert.DoesNotContain("database password leaked", payload);
        }
    }

    private static (ServiceProvider Provider, IProblemDetailsService ProblemDetailsService) CreateServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context => context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
        });
        var provider = services.BuildServiceProvider();
        return (provider, provider.GetRequiredService<IProblemDetailsService>());
    }

    private static DefaultHttpContext CreateContext(IServiceProvider provider, Stream responseBody)
    {
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Path = "/api/orders/42";
        context.Response.Body = responseBody;
        return context;
    }
}



