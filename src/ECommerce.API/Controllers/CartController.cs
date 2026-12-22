using System.Security.Claims;
using ECommerce.API.Middleware;
using ECommerce.API.Authorization;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Cart.Add;
using ECommerce.Application.Features.Cart.Get;
using ECommerce.Application.Features.Cart.Remove;
using ECommerce.Application.Features.Cart.Update;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.CartOwner)]
[Route("api/cart")]
public sealed class CartController : ControllerBase
{
    private readonly IGetCurrentCartService _getCart;
    private readonly IAddCartItemService _addItem;
    private readonly IUpdateCartItemService _updateItem;
    private readonly IRemoveCartItemService _removeItem;
    private readonly ValidationBehavior<AddCartItemRequest, CurrentCartResponse> _addValidation;
    private readonly ValidationBehavior<UpdateCartItemRequest, CurrentCartResponse> _updateValidation;

    public CartController(
        IGetCurrentCartService getCart,
        IAddCartItemService addItem,
        IUpdateCartItemService updateItem,
        IRemoveCartItemService removeItem,
        ValidationBehavior<AddCartItemRequest, CurrentCartResponse> addValidation,
        ValidationBehavior<UpdateCartItemRequest, CurrentCartResponse> updateValidation)
    {
        _getCart = getCart;
        _addItem = addItem;
        _updateItem = updateItem;
        _removeItem = removeItem;
        _addValidation = addValidation;
        _updateValidation = updateValidation;
    }

    [HttpGet]
    [ProducesResponseType(typeof(CurrentCartResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCurrent() =>
        Ok(await _getCart.GetAsync(GetUserId(), HttpContext.RequestAborted));

    [HttpPost("items")]
    [ProducesResponseType(typeof(CurrentCartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddItem(AddCartItemRequest request)
    {
        var response = await _addValidation.HandleAsync(
            request,
            cancellationToken => _addItem.AddAsync(GetUserId(), request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }

    [HttpPut("items/{itemId:guid}")]
    [ProducesResponseType(typeof(CurrentCartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(Guid itemId, UpdateCartItemRequest request)
    {
        var response = await _updateValidation.HandleAsync(
            request,
            cancellationToken => _updateItem.UpdateAsync(GetUserId(), itemId, request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }

    [HttpDelete("items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveItem(Guid itemId)
    {
        await _removeItem.RemoveAsync(GetUserId(), itemId, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Clear()
    {
        await _removeItem.ClearAsync(GetUserId(), HttpContext.RequestAborted);
        return NoContent();
    }

    private Guid GetUserId() =>
        Guid.TryParse(User.FindFirstValue("sub"), out var userId)
            ? userId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");
}
