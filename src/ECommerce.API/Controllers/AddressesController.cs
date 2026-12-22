using System.Security.Claims;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Addresses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ECommerce.API.Controllers;
[ApiController]
[Authorize]
[Route("api/addresses")]
public sealed class AddressesController : ControllerBase
{
    private readonly IAddressService _addresses;
    private readonly ValidationBehavior<AddressRequest, AddressResponse> _validation;
    public AddressesController(IAddressService addresses, ValidationBehavior<AddressRequest, AddressResponse> validation) { _addresses=addresses; _validation=validation; }
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AddressResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List() => Ok(await _addresses.ListAsync(GetUserId(), HttpContext.RequestAborted));
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id) => Ok(await _addresses.GetAsync(GetUserId(), id, HttpContext.RequestAborted));
    [HttpPost]
    [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(AddressRequest request)
    {
        var result = await _validation.HandleAsync(request, ct => _addresses.CreateAsync(GetUserId(), request, ct), HttpContext.RequestAborted);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
    }
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, AddressRequest request) => Ok(await _validation.HandleAsync(request, ct => _addresses.UpdateAsync(GetUserId(), id, request, ct), HttpContext.RequestAborted));
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id) { await _addresses.DeleteAsync(GetUserId(), id, HttpContext.RequestAborted); return NoContent(); }
    private Guid GetUserId() => Guid.TryParse(User.FindFirstValue("sub"), out var id) ? id : throw new UnauthorizedAccessException("A valid user subject is required.");
}
