using System.Security.Claims;
using ECommerce.API.Authorization;
using ECommerce.API.Middleware;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Returns.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Route("api/admin/returns")]
public sealed class AdminReturnsController : ControllerBase
{
    private readonly IAdminReturnDecisionService _returns;
    private readonly ValidationBehavior<AdminReturnDecisionRequest, AdminReturnDecisionResponse> _validation;

    public AdminReturnsController(IAdminReturnDecisionService returns, ValidationBehavior<AdminReturnDecisionRequest, AdminReturnDecisionResponse> validation)
    {
        _returns = returns;
        _validation = validation;
    }

    [HttpPut("{returnRequestId:guid}/decision")]
    [ProducesResponseType(typeof(AdminReturnDecisionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Decide(Guid returnRequestId, AdminReturnDecisionRequest request)
    {
        var adminUserId = Guid.TryParse(User.FindFirstValue("sub"), out var parsedId)
            ? parsedId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");
        var response = await _validation.HandleAsync(
            request,
            cancellationToken => _returns.DecideAsync(returnRequestId, adminUserId, request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }
}
