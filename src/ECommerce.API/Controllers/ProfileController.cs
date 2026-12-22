using System.Security.Claims;
using ECommerce.Application.Behaviors;
using ECommerce.Application.Features.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ECommerce.API.Controllers;
[ApiController]
[Authorize]
[Route("api/profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly IProfileService _profiles;
    private readonly ValidationBehavior<UpdateProfileRequest, ProfileResponse> _validation;
    public ProfileController(IProfileService profiles, ValidationBehavior<UpdateProfileRequest, ProfileResponse> validation) { _profiles = profiles; _validation = validation; }
    [HttpGet]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get() => Ok(await _profiles.GetAsync(GetUserId(), HttpContext.RequestAborted));
    [HttpPut]
    [ProducesResponseType(typeof(ProfileResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update(UpdateProfileRequest request) => Ok(await _validation.HandleAsync(request, ct => _profiles.UpdateAsync(GetUserId(), request, ct), HttpContext.RequestAborted));
    private Guid GetUserId() => Guid.TryParse(User.FindFirstValue("sub"), out var userId) ? userId : throw new UnauthorizedAccessException("A valid user subject is required.");
}
