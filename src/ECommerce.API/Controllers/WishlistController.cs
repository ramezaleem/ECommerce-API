using ECommerce.Application.Features.Wishlist;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace ECommerce.API.Controllers;
[ApiController]
[Authorize]
[Route("api/wishlist")]
public sealed class WishlistController : ControllerBase
{
    private readonly WishlistService _wishlist;
    public WishlistController ( WishlistService wishlist ) => _wishlist = wishlist;
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WishlistItemResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List () => Ok(await _wishlist.ListAsync(GetUserId(), HttpContext.RequestAborted));
    [HttpPost("items/{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Add ( Guid productId )
    { await _wishlist.AddAsync(GetUserId(), productId, HttpContext.RequestAborted); return NoContent(); }
    [HttpDelete("items/{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remove ( Guid productId )
    { await _wishlist.RemoveAsync(GetUserId(), productId, HttpContext.RequestAborted); return NoContent(); }
    private Guid GetUserId () => Guid.TryParse(User.FindFirstValue("sub"), out var userId) ? userId : throw new ECommerce.API.Middleware.ApiProblemException(401, "Unauthorized", "A valid user subject is required.");
}
