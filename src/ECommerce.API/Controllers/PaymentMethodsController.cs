using System.Security.Claims;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.PaymentMethods;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize]
[Route("api/payment-methods")]
public sealed class PaymentMethodsController : ControllerBase
{
    private readonly ISavedPaymentMethodService _methods;
    private readonly ValidationBehavior<SavePaymentMethodRequest, SavedPaymentMethodResponse> _validation;

    public PaymentMethodsController(
        ISavedPaymentMethodService methods,
        ValidationBehavior<SavePaymentMethodRequest, SavedPaymentMethodResponse> validation)
    {
        _methods = methods;
        _validation = validation;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SavedPaymentMethodResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List() =>
        Ok(await _methods.ListAsync(GetUserId(), HttpContext.RequestAborted));

    [HttpPost]
    [ProducesResponseType(typeof(SavedPaymentMethodResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Add(SavePaymentMethodRequest request)
    {
        var response = await _validation.HandleAsync(
            request,
            cancellationToken => _methods.AddAsync(GetUserId(), request, cancellationToken),
            HttpContext.RequestAborted);
        return Created($"{Request.Path}/{response.Id}", response);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _methods.DeleteAsync(GetUserId(), id, HttpContext.RequestAborted);
        return NoContent();
    }

    private Guid GetUserId() =>
        Guid.TryParse(User.FindFirstValue("sub"), out var userId)
            ? userId
            : throw new UnauthorizedAccessException("A valid user subject is required.");
}
