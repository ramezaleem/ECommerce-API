using ECommerce.Application.Features.Reviews.Summary;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Route("api/products/{productId:guid}/reviews/summary")]
public sealed class ProductReviewSummaryController : ControllerBase
{
    private readonly IReviewRatingSummaryService _summaries;
    public ProductReviewSummaryController(IReviewRatingSummaryService summaries) => _summaries = summaries;

    [HttpGet]
    [ProducesResponseType(typeof(ReviewRatingSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid productId) =>
        Ok(await _summaries.GetAsync(productId, HttpContext.RequestAborted));
}
