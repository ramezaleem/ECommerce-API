using System.Security.Claims;
using ECommerce.API.Authorization;
using ECommerce.API.Middleware;
using ECommerce.Application.Features.Orders.History;
using ECommerce.Application.Features.Orders.List;
using ECommerce.Application.Features.Orders.Details;
using ECommerce.Application.Features.Orders.Cancel;
using ECommerce.Application.Behaviors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.CartOwner)]
[Route("api/orders")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderStatusHistoryService _history;
    private readonly IGetMyOrdersService _orders;
    private readonly ValidationBehavior<GetMyOrdersQuery, MyOrdersPageResponse> _listValidation;
    private readonly IOrderDetailsService _details;
    private readonly ICancelOrderService _cancel;

    public OrdersController(
        IOrderStatusHistoryService history,
        IGetMyOrdersService orders,
        ValidationBehavior<GetMyOrdersQuery, MyOrdersPageResponse> listValidation,
        IOrderDetailsService details,
        ICancelOrderService cancel)
    {
        _history = history;
        _orders = orders;
        _listValidation = listValidation;
        _details = details;
        _cancel = cancel;
    }

    [HttpGet("{orderId:guid}")]
    [ProducesResponseType(typeof(OrderDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetails(Guid orderId) =>
        Ok(await _details.GetAsync(orderId, GetUserId(), HttpContext.RequestAborted));

    [HttpPost("{orderId:guid}/cancel")]
    [ProducesResponseType(typeof(CancelOrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid orderId) =>
        Ok(await _cancel.CancelAsync(orderId, GetUserId(), HttpContext.RequestAborted));

    [HttpGet]
    [ProducesResponseType(typeof(MyOrdersPageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine([FromQuery] GetMyOrdersQuery query)
    {
        var response = await _listValidation.HandleAsync(
            query,
            cancellationToken => _orders.GetAsync(GetUserId(), query, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }

    [HttpGet("{orderId:guid}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<OrderStatusHistoryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStatusHistory(Guid orderId) =>
        Ok(await _history.GetAsync(orderId, GetUserId(), HttpContext.RequestAborted));

    private Guid GetUserId() =>
        Guid.TryParse(User.FindFirstValue("sub"), out var userId)
            ? userId
            : throw new ApiProblemException(StatusCodes.Status401Unauthorized, "Unauthorized", "A valid user subject is required.");
}
