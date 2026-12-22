using ECommerce.API.Authorization;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Products.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ECommerce.API.Controllers;
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Route("api/admin/products")]
public sealed class AdminProductsController : ControllerBase
{
    private readonly IAdminProductService _products;
    private readonly ValidationBehavior<CreateProductAdminRequest, ProductAdminResponse> _createValidation;
    private readonly ValidationBehavior<UpdateProductAdminRequest, ProductAdminResponse> _updateValidation;
    public AdminProductsController ( IAdminProductService products, ValidationBehavior<CreateProductAdminRequest, ProductAdminResponse> createValidation, ValidationBehavior<UpdateProductAdminRequest, ProductAdminResponse> updateValidation )
    { _products = products; _createValidation = createValidation; _updateValidation = updateValidation; }
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProductAdminResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List () => Ok(await _products.ListAsync(HttpContext.RequestAborted));
    [HttpPost]
    [ProducesResponseType(typeof(ProductAdminResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create ( CreateProductAdminRequest request )
    {
        var product = await _createValidation.HandleAsync(request, ct => _products.CreateAsync(request, ct), HttpContext.RequestAborted);
        return Created($"/api/admin/products/{product.Id}", product);
    }
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ProductAdminResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Update ( Guid id, UpdateProductAdminRequest request ) =>
        Ok(await _updateValidation.HandleAsync(request, ct => _products.UpdateAsync(id, request, ct), HttpContext.RequestAborted));
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate ( Guid id, [FromQuery] Guid version )
    { await _products.DeactivateAsync(id, version, HttpContext.RequestAborted); return NoContent(); }
}
