using ECommerce.API.Authorization;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Coupons.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
[Route("api/admin/coupons")]
public sealed class AdminCouponsController : ControllerBase
{
    private readonly ICouponAdminService _service;
    private readonly ValidationBehavior<CreateCouponRequest, CouponAdminResponse> _createValidation;
    private readonly ValidationBehavior<UpdateCouponRequest, CouponAdminResponse> _updateValidation;
    private readonly ValidationBehavior<DeactivateCouponRequest, bool> _deactivateValidation;

    public AdminCouponsController(
        ICouponAdminService service,
        ValidationBehavior<CreateCouponRequest, CouponAdminResponse> createValidation,
        ValidationBehavior<UpdateCouponRequest, CouponAdminResponse> updateValidation,
        ValidationBehavior<DeactivateCouponRequest, bool> deactivateValidation)
    {
        _service = service;
        _createValidation = createValidation;
        _updateValidation = updateValidation;
        _deactivateValidation = deactivateValidation;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CouponAdminResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List() => Ok(await _service.ListAsync(HttpContext.RequestAborted));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CouponAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id) => Ok(await _service.GetAsync(id, HttpContext.RequestAborted));

    [HttpPost]
    [ProducesResponseType(typeof(CouponAdminResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateCouponRequest request)
    {
        var coupon = await _createValidation.HandleAsync(
            request,
            cancellationToken => _service.CreateAsync(request, cancellationToken),
            HttpContext.RequestAborted);
        return CreatedAtAction(nameof(Get), new { id = coupon.Id }, coupon);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CouponAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, UpdateCouponRequest request)
    {
        var coupon = await _updateValidation.HandleAsync(
            request,
            cancellationToken => _service.UpdateAsync(id, request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(coupon);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Deactivate(Guid id, DeactivateCouponRequest request)
    {
        await _deactivateValidation.HandleAsync(
            request,
            async cancellationToken =>
            {
                await _service.DeactivateAsync(id, request.Version, cancellationToken);
                return true;
            },
            HttpContext.RequestAborted);
        return NoContent();
    }
}
