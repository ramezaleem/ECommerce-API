using System.Security.Claims;
using ECommerce.API.Authorization;
using ECommerce.API.Middleware;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Checkout;
using ECommerce.Application.Features.Orders.Create;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.CartOwner)]
[Route("api/checkout")]
public sealed class CheckoutController : ControllerBase
{
    private readonly ICreateOrderService _createOrder;
    private readonly ValidationBehavior<CheckoutRequest, CheckoutResponse> _validation;

    public CheckoutController(
        ICreateOrderService createOrder,
        ValidationBehavior<CheckoutRequest, CheckoutResponse> validation)
    {
        _createOrder = createOrder;
        _validation = validation;
    }

    [HttpPost("orders")]
    [ProducesResponseType(typeof(CheckoutResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateOrder(CheckoutRequest request)
    {
        var response = await _validation.HandleAsync(
            request,
            cancellationToken => _createOrder.CreateAsync(GetUserId(), request, cancellationToken),
            HttpContext.RequestAborted);

        return StatusCode(StatusCodes.Status201Created, response);
    }

    private Guid GetUserId() =>
        Guid.TryParse(User.FindFirstValue("sub"), out var userId)
            ? userId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");
}
