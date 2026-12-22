using ECommerce.API.Authorization;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ECommerce.API.Controllers;
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Route("api/admin/categories")]
public sealed class AdminCategoriesController : ControllerBase
{
    private readonly ICategoryService _categories;
    private readonly ValidationBehavior<CategoryRequest, CategoryResponse> _validation;
    public AdminCategoriesController ( ICategoryService categories, ValidationBehavior<CategoryRequest, CategoryResponse> validation ) { _categories = categories; _validation = validation; }
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List () => Ok(await _categories.ListAdminAsync(HttpContext.RequestAborted));
    [HttpPost]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create ( CategoryRequest request )
    {
        var category = await _validation.HandleAsync(request, ct => _categories.CreateAsync(request, ct), HttpContext.RequestAborted);
        return Created($"/api/categories/{category.Slug}", category);
    }
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update ( Guid id, CategoryRequest request ) => Ok(await _validation.HandleAsync(request, ct => _categories.UpdateAsync(id, request, ct), HttpContext.RequestAborted));
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate ( Guid id ) { await _categories.DeactivateAsync(id, HttpContext.RequestAborted); return NoContent(); }
}
