using ECommerce.Application.Behaviors;
using ECommerce.Application.Authorization;
using ECommerce.Application.Features.Auth.Register;
using ECommerce.Application.Features.Auth.Login;
using ECommerce.Application.Features.Auth.VerifyEmail;
using ECommerce.Application.Features.Auth.Google;
using ECommerce.Application.Features.Addresses;
using ECommerce.Application.Features.PaymentMethods;
using ECommerce.Application.Features.Categories;
using ECommerce.Application.Features.Products.Admin;
using ECommerce.Application.Features.Cart;
using ECommerce.Application.Features.Wishlist;
using ECommerce.Application.Features.Orders.Create;
using ECommerce.Application.Features.Orders.History;
using ECommerce.Application.Features.Orders.Details;
using ECommerce.Application.Features.Orders.Cancel;
using ECommerce.Application.Features.Orders.AdminStatus;
using ECommerce.Application.Features.Coupons.Admin;
using ECommerce.Application.Features.Reviews.Create;
using ECommerce.Application.Features.Reviews.Update;
using ECommerce.Application.Features.Reviews.Admin;
using ECommerce.Application.Features.Reviews.Summary;
using ECommerce.Application.Features.Returns.Create;
using ECommerce.Application.Features.Returns.Admin;
using ECommerce.Domain.Coupons;
using ECommerce.Domain.Catalog;
using ECommerce.Application.Features.Auth.Refresh;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Middleware;

/// <summary>
/// An expected API failure with a safe, client-facing ProblemDetails response.
/// Use 409 for state conflicts and 422 for semantically invalid requests.
/// </summary>
public sealed class ApiProblemException : Exception
{
    public ApiProblemException(int statusCode, string title, string detail) : base(detail)
    {
        if (statusCode is < 400 or > 499)
            throw new ArgumentOutOfRangeException(nameof(statusCode), "API problem status codes must be 4xx.");

        StatusCode = statusCode;
        Title = title;
        Detail = detail;
    }

    public int StatusCode { get; }
    public string Title { get; }
    public string Detail { get; }

    public static ApiProblemException Conflict(string detail) =>
        new(StatusCodes.Status409Conflict, "Conflict", detail);

    public static ApiProblemException UnprocessableEntity(string detail) =>
        new(StatusCodes.Status422UnprocessableEntity, "Unprocessable Entity", detail);
}

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IProblemDetailsService problemDetailsService)
    {
        _next = next;
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ResourceOwnershipException ex)
        {
            _logger.LogInformation("Resource ownership check denied access.");
            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status403Forbidden,
                    Title = "Forbidden",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }        catch (InvalidRefreshTokenException ex)
        {
            _logger.LogInformation("Refresh token rejected.");
            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Invalid refresh token",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }        catch (InvalidVerificationTokenException ex)
        {
            _logger.LogInformation("Email verification token rejected.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 400, Title = "Invalid verification token", Detail = ex.Message, Instance = context.Request.Path } });
        }
        catch (EmailNotVerifiedException ex)
        {
            _logger.LogInformation("Login rejected because email is not verified.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 403, Title = "Email verification required", Detail = ex.Message, Instance = context.Request.Path } });
        }        catch (InvalidCredentialsException ex)
        {
            _logger.LogInformation("Login rejected because credentials were invalid.");
            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Invalid credentials",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }        catch (EmailAlreadyRegisteredException ex)
        {
            _logger.LogInformation(ex, "Registration rejected because the email already exists.");
            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Email already registered",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (RequestValidationException ex)
        {
            _logger.LogInformation("Request failed validation with {ValidationErrorCount} errors.", ex.Errors.Sum(pair => pair.Value.Length));
            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ValidationProblemDetails(ex.Errors.ToDictionary(pair => pair.Key, pair => pair.Value))
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "One or more validation errors occurred.",
                    Instance = context.Request.Path
                }
            });
        }
        catch (CouponNotFoundException ex)
        {
            _logger.LogInformation("Coupon admin resource was not found.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Coupon not found",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (Exception ex) when (ex is CouponCodeConflictException or CouponConcurrencyException)
        {
            _logger.LogInformation("Coupon admin mutation conflicted.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Coupon conflict",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (AdminOrderStatusRequestException ex)
        {
            _logger.LogInformation("Admin submitted an unsupported order status request.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ValidationProblemDetails(new Dictionary<string, string[]>
                {
                    ["status"] = ex.Errors.ToArray()
                })
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Invalid order status transition",
                    Instance = context.Request.Path
                }
            });
        }
        catch (AdminOrderStatusException ex) when (ex.Failure == AdminOrderStatusFailure.OrderNotFound)
        {
            _logger.LogInformation("Admin requested status transition for a missing order.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Order not found",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (AdminOrderStatusException ex)
        {
            _logger.LogInformation("Admin order status transition conflicted: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Order status transition conflict",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (OrderCancellationException ex) when (ex.Failure == OrderCancellationFailure.OrderNotFound)
        {
            _logger.LogInformation("Order cancellation requested for an unavailable order.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Order not found",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (OrderCancellationException ex)
        {
            _logger.LogInformation("Order cancellation rejected: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Order cannot be cancelled",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (Exception ex) when (ex is OrderHistoryNotFoundException or OrderDetailsNotFoundException)
        {
            _logger.LogInformation("Order status history was requested for an unavailable order.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Order not found",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (CheckoutNotReadyException ex)
        {
            _logger.LogInformation("Checkout could not proceed because {FailureCount} validation checks failed.", ex.Failures.Count);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Checkout cannot proceed",
                    Detail = string.Join(", ", ex.Failures),
                    Instance = context.Request.Path
                }
            });
        }
        catch (ReviewCreationException ex) when (ex.Failure is ReviewCreationFailure.ProductNotFound or ReviewCreationFailure.OrderNotFound)
        {
            _logger.LogInformation("Review target was not found: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 404, Title = "Review resource not found", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReviewCreationException ex)
        {
            _logger.LogInformation("Review creation was rejected: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 409, Title = "Review could not be created", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReviewUpdateException ex) when (ex.Failure == ReviewUpdateFailure.ReviewNotFound)
        {
            _logger.LogInformation("Review update target was not found for the authenticated user.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 404, Title = "Review not found", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReviewUpdateException ex)
        {
            _logger.LogInformation("Review update was rejected: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 409, Title = "Review update conflict", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReviewModerationException ex) when (ex.Failure == ReviewModerationFailure.ReviewNotFound)
        {
            _logger.LogInformation("Review moderation target was not found.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 404, Title = "Review not found", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReviewModerationException ex)
        {
            _logger.LogInformation("Review moderation was rejected: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 409, Title = "Review moderation conflict", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReviewRatingSummaryNotFoundException ex)
        {
            _logger.LogInformation("Rating summary requested for an unavailable product.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 404, Title = "Product not found", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReturnRequestException ex) when (ex.Failure is ReturnRequestFailure.OrderNotFound or ReturnRequestFailure.OrderItemNotFound)
        {
            _logger.LogInformation("Return request resource was not found: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 404, Title = "Return request resource not found", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReturnRequestException ex) when (ex.Failure == ReturnRequestFailure.InvalidRequest)
        {
            _logger.LogInformation("Return request input was rejected.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 400, Title = "Invalid return request", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (ReturnRequestException ex)
        {
            _logger.LogInformation("Return request was rejected: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 409, Title = "Return request cannot be created", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (AdminReturnDecisionException ex) when (ex.Failure == AdminReturnDecisionFailure.ReturnRequestNotFound)
        {
            _logger.LogInformation("Admin return decision target was not found.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails { Status = 404, Title = "Return request not found", Detail = ex.Message, Instance = context.Request.Path }
            });
        }
        catch (AdminReturnDecisionException ex)
        {
            _logger.LogInformation("Admin return decision was rejected: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = ex.Failure == AdminReturnDecisionFailure.InvalidDecision
                ? StatusCodes.Status400BadRequest
                : StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = context.Response.StatusCode,
                    Title = ex.Failure == AdminReturnDecisionFailure.InvalidDecision ? "Invalid return decision" : "Return decision conflict",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (OrderCreationException ex) when (ex.Failure is OrderCreationFailure.AddressNotFound or OrderCreationFailure.CartNotFound)
        {
            _logger.LogInformation("Checkout resource was not found: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Checkout resource not found",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (OrderCreationException ex)
        {
            _logger.LogInformation("Order creation was rejected: {Failure}.", ex.Failure);
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Order could not be created",
                    Detail = ex.Message,
                    Instance = context.Request.Path
                }
            });
        }
        catch (Exception ex) when (ex is WishlistProductNotFoundException or WishlistItemNotFoundException)
        {
            _logger.LogInformation("Wishlist product or item was not found for the authenticated user.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 404, Title = "Wishlist item not found", Detail = ex.Message, Instance = context.Request.Path } });
        }        catch (Exception ex) when (ex is CartProductNotFoundException or CartItemNotFoundException)
        {
            _logger.LogInformation("Cart resource not found for the authenticated user.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 404, Title = "Cart item not found", Detail = ex.Message, Instance = context.Request.Path } });
        }
        catch (Exception ex) when (ex is CartProductUnavailableException or CartStockConflictException)
        {
            _logger.LogInformation("Cart mutation rejected because product availability or stock changed.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 409, Title = "Cart cannot be updated", Detail = ex.Message, Instance = context.Request.Path } });
        }
        catch (CartQuantityLimitException ex)
        {
            _logger.LogInformation("Cart quantity limit rejected.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 422, Title = "Invalid cart quantity", Detail = ex.Message, Instance = context.Request.Path } });
        }        catch (ProductNotFoundException ex)
        {
            _logger.LogInformation("Product not found.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 404, Title = "Product not found", Detail = ex.Message, Instance = context.Request.Path } });
        }
        catch (ProductSlugConflictException ex)
        {
            _logger.LogInformation("Product slug conflict.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 409, Title = "Product slug already exists", Detail = ex.Message, Instance = context.Request.Path } });
        }
        catch (ProductCategoryNotAvailableException ex)
        {
            _logger.LogInformation("Product category is unavailable.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 422, Title = "Unprocessable Entity", Detail = ex.Message, Instance = context.Request.Path } });
        }
        catch (ProductConcurrencyException ex)
        {
            _logger.LogInformation("Concurrent product update rejected.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 409, Title = "Product changed", Detail = ex.Message, Instance = context.Request.Path } });
        }        catch (CategoryNotFoundException ex)
        {
            _logger.LogInformation("Category not found.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 404, Title = "Category not found", Detail = ex.Message, Instance = context.Request.Path } });
        }
        catch (CategorySlugConflictException ex)
        {
            _logger.LogInformation("Category slug conflict.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 409, Title = "Category slug already exists", Detail = ex.Message, Instance = context.Request.Path } });
        }        catch (SavedPaymentMethodNotFoundException ex)
        {
            _logger.LogInformation("Saved payment method was not found for the authenticated user.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 404, Title = "Payment method not found", Detail = ex.Message, Instance = context.Request.Path } });
        }
        catch (ExpiredPaymentMethodException ex)
        {
            _logger.LogInformation("Expired payment method rejected.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 422, Title = "Unprocessable Entity", Detail = ex.Message, Instance = context.Request.Path } });
        }        catch (AddressNotFoundException ex)
        {
            _logger.LogInformation("Address was not found for the authenticated user.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear(); CorrelationIdMiddleware.SetResponseHeader(context); context.Response.StatusCode = StatusCodes.Status404NotFound;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = new ProblemDetails { Status = 404, Title = "Address not found", Detail = ex.Message, Instance = context.Request.Path } });
        }        catch (ApiProblemException ex)
        {
            _logger.LogInformation("Request rejected with status {StatusCode}: {Title}", ex.StatusCode, ex.Title);
            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = ex.StatusCode;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = ex.StatusCode,
                    Title = ex.Title,
                    Detail = ex.Detail,
                    Instance = context.Request.Path
                }
            });
        }
        catch (Exception ex) when (ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException { Number: 1205 })
        {
            _logger.LogInformation("A request was rejected after a database deadlock during a concurrent operation.");
            if (context.Response.HasStarted) throw;
            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Conflict",
                    Detail = "The request conflicted with another operation. Please retry.",
                    Instance = context.Request.Path
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred.");
            if (context.Response.HasStarted)
                throw;

            context.Response.Clear();
            CorrelationIdMiddleware.SetResponseHeader(context);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await _problemDetailsService.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "An unexpected error occurred.",
                    Detail = "An internal server error occurred.",
                    Instance = context.Request.Path
                }
            });
        }
    }
}



