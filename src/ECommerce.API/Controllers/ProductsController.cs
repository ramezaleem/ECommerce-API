using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Products.List;
using ECommerce.Application.Features.Products.Details;
using ECommerce.Application.Features.Products.Highlights;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductListService _products;
    private readonly IProductDetailsService _details;
    private readonly IProductHighlightsService _highlights;
    private readonly ValidationBehavior<ProductHighlightsQuery, IReadOnlyList<ProductListItem>> _highlightsValidation;
    private readonly ValidationBehavior<ProductListQuery, ProductListResponse> _validation;

    public ProductsController(
        IProductListService products,
        IProductDetailsService details,
        IProductHighlightsService highlights,
        ValidationBehavior<ProductHighlightsQuery, IReadOnlyList<ProductListItem>> highlightsValidation,
        ValidationBehavior<ProductListQuery, ProductListResponse> validation)
    {
        _products = products;
        _details = details;
        _highlights = highlights;
        _highlightsValidation = highlightsValidation;
        _validation = validation;
    }

    [HttpGet("collections/featured")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductListItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Featured([FromQuery] ProductHighlightsQuery query)
    {
        var result = await _highlightsValidation.HandleAsync(
            query,
            cancellationToken => _highlights.GetFeaturedAsync(query, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("collections/new-arrivals")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductListItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> NewArrivals([FromQuery] ProductHighlightsQuery query)
    {
        var result = await _highlightsValidation.HandleAsync(
            query,
            cancellationToken => _highlights.GetNewArrivalsAsync(query, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("{slug}")]
    [ProducesResponseType(typeof(ProductDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBySlug(string slug) =>
        Ok(await _details.GetAsync(slug, HttpContext.RequestAborted));
    [HttpGet]
    [ProducesResponseType(typeof(ProductListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] ProductListQuery query)
    {
        var result = await _validation.HandleAsync(
            query,
            cancellationToken => _products.SearchAsync(query, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(result);
    }
}
