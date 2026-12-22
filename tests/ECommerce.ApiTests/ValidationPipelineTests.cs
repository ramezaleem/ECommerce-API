using ECommerce.API.Middleware;
using ECommerce.Application.Behaviors;
using ECommerce.Application.DTOs.Products;
using ECommerce.Application.Extensions;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace ECommerce.ApiTests;

public class ValidationPipelineTests
{
    [Fact]
    public async Task Valid_product_request_reaches_the_next_handler()
    {
        using var provider = new ServiceCollection().AddApplicationServices().BuildServiceProvider();
        var behavior = provider.GetRequiredService<ValidationBehavior<CreateProductRequest, string>>();
        var handlerCalled = false;

        var response = await behavior.HandleAsync(
            new CreateProductRequest { Name = "Keyboard", Price = 89.99m, StockQuantity = 12 },
            _ =>
            {
                handlerCalled = true;
                return Task.FromResult("created");
            });

        Assert.True(handlerCalled);
        Assert.Equal("created", response);
    }

    [Fact]
    public async Task Invalid_product_request_stops_before_the_handler_and_reports_all_fields()
    {
        using var provider = new ServiceCollection().AddApplicationServices().BuildServiceProvider();
        var behavior = provider.GetRequiredService<ValidationBehavior<CreateProductRequest, string>>();
        var handlerCalled = false;

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() => behavior.HandleAsync(
            new CreateProductRequest { Name = " ", Price = 0, StockQuantity = -1 },
            _ =>
            {
                handlerCalled = true;
                return Task.FromResult("created");
            }));

        Assert.False(handlerCalled);
        Assert.Contains("Name", exception.Errors.Keys);
        Assert.Contains("Price", exception.Errors.Keys);
        Assert.Contains("StockQuantity", exception.Errors.Keys);
    }

    [Fact]
    public async Task Validation_failure_is_returned_as_400_validation_problem_details()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddProblemDetails();
        using var provider = services.BuildServiceProvider();
        using var responseBody = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = provider };
        context.Request.Path = "/api/test";
        context.Response.Body = responseBody;
        var failure = new RequestValidationException(new[]
        {
            new ValidationFailure("Name", "Name must not be empty.")
        });
        var middleware = new GlobalExceptionMiddleware(
            _ => throw failure,
            provider.GetRequiredService<ILogger<GlobalExceptionMiddleware>>(),
            provider.GetRequiredService<IProblemDetailsService>());

        await middleware.InvokeAsync(context);

        responseBody.Position = 0;
        using var problem = await JsonDocument.ParseAsync(responseBody);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal("One or more validation errors occurred.", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal("Name must not be empty.", problem.RootElement.GetProperty("errors").GetProperty("Name")[0].GetString());
    }
}
