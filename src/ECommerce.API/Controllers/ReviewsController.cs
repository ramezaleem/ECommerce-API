using System.Security.Claims;
using ECommerce.API.Authorization;
using ECommerce.API.Middleware;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Reviews.Create;
using ECommerce.Application.Features.Reviews.Update;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.CartOwner)]
[Route("api/reviews")]
public sealed class ReviewsController : ControllerBase
{
    private readonly IUpdateReviewService _reviews;
    private readonly ValidationBehavior<UpdateReviewRequest, ReviewResponse> _validation;

    public ReviewsController(IUpdateReviewService reviews, ValidationBehavior<UpdateReviewRequest, ReviewResponse> validation)
    {
        _reviews = reviews;
        _validation = validation;
    }

    [HttpPut("{reviewId:guid}")]
    [ProducesResponseType(typeof(ReviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid reviewId, UpdateReviewRequest request)
    {
        var userId = Guid.TryParse(User.FindFirstValue("sub"), out var parsedUserId)
            ? parsedUserId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");
        var response = await _validation.HandleAsync(
            request,
            cancellationToken => _reviews.UpdateAsync(reviewId, userId, request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }
}
