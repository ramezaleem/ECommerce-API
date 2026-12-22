using System.Security.Claims;
using ECommerce.API.Authorization;
using ECommerce.API.Middleware;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Orders.AdminStatus;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Route("api/admin/orders")]
public sealed class AdminOrdersController : ControllerBase
{
    private readonly IAdminOrderStatusService _service;
    private readonly ValidationBehavior<AdminOrderStatusRequest, AdminOrderStatusResponse> _validation;

    public AdminOrdersController(
        IAdminOrderStatusService service,
        ValidationBehavior<AdminOrderStatusRequest, AdminOrderStatusResponse> validation)
    {
        _service = service;
        _validation = validation;
    }

    [HttpPut("{orderId:guid}/status")]
    [ProducesResponseType(typeof(AdminOrderStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AdvanceStatus(Guid orderId, AdminOrderStatusRequest request)
    {
        var response = await _validation.HandleAsync(
            request,
            cancellationToken => _service.AdvanceAsync(orderId, GetUserId(), request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }

    private Guid GetUserId() =>
        Guid.TryParse(User.FindFirstValue("sub"), out var userId)
            ? userId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");
}
