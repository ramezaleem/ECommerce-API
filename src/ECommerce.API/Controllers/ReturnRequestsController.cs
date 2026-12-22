using System.Security.Claims;
using ECommerce.API.Authorization;
using ECommerce.API.Middleware;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Returns.Create;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.CartOwner)]
[Route("api/orders/{orderId:guid}/returns")]
public sealed class ReturnRequestsController : ControllerBase
{
    private readonly ICreateReturnRequestService _returns;
    private readonly ValidationBehavior<CreateReturnRequestRequest, ReturnRequestResponse> _validation;

    public ReturnRequestsController(ICreateReturnRequestService returns, ValidationBehavior<CreateReturnRequestRequest, ReturnRequestResponse> validation)
    {
        _returns = returns;
        _validation = validation;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ReturnRequestResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(Guid orderId, CreateReturnRequestRequest request)
    {
        var userId = Guid.TryParse(User.FindFirstValue("sub"), out var parsedUserId)
            ? parsedUserId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");
        var response = await _validation.HandleAsync(
            request,
            cancellationToken => _returns.CreateAsync(userId, orderId, request, cancellationToken),
            HttpContext.RequestAborted);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
