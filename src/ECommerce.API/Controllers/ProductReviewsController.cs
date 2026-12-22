using System.Security.Claims;
using ECommerce.API.Authorization;
using ECommerce.API.Middleware;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Reviews.Create;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.CartOwner)]
[Route("api/products/{productId:guid}/reviews")]
public sealed class ProductReviewsController : ControllerBase
{
    private readonly ICreateReviewService _reviews;
    private readonly ValidationBehavior<CreateReviewRequest, ReviewResponse> _validation;

    public ProductReviewsController(ICreateReviewService reviews, ValidationBehavior<CreateReviewRequest, ReviewResponse> validation)
    {
        _reviews = reviews;
        _validation = validation;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ReviewResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(Guid productId, CreateReviewRequest request)
    {
        var userId = Guid.TryParse(User.FindFirstValue("sub"), out var parsedUserId)
            ? parsedUserId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");

        var response = await _validation.HandleAsync(
            request,
            cancellationToken => _reviews.CreateAsync(userId, productId, request, cancellationToken),
            HttpContext.RequestAborted);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
