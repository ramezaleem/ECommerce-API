using System.Security.Claims;
using ECommerce.API.Authorization;
using ECommerce.API.Middleware;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Reviews.Admin;
using ECommerce.Domain.Catalog;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Route("api/admin/reviews")]
public sealed class AdminReviewsController : ControllerBase
{
    private readonly IReviewModerationService _reviews;
    private readonly ValidationBehavior<ModerateReviewRequest, ReviewModerationResponse> _validation;

    public AdminReviewsController(IReviewModerationService reviews, ValidationBehavior<ModerateReviewRequest, ReviewModerationResponse> validation)
    {
        _reviews = reviews;
        _validation = validation;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ReviewModerationResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] ReviewModerationStatus? status) =>
        Ok(await _reviews.ListAsync(status, HttpContext.RequestAborted));

    [HttpPut("{reviewId:guid}/moderation")]
    [ProducesResponseType(typeof(ReviewModerationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Moderate(Guid reviewId, ModerateReviewRequest request)
    {
        var moderatorId = Guid.TryParse(User.FindFirstValue("sub"), out var parsedId)
            ? parsedId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");
        var response = await _validation.HandleAsync(
            request,
            cancellationToken => _reviews.ModerateAsync(reviewId, moderatorId, request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }
}
