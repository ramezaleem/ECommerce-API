using ECommerce.Application.Behaviors;
using ECommerce.API.Authorization;
using Microsoft.AspNetCore.Authorization;
using ECommerce.Application.Features.Auth.Login;
using ECommerce.Application.Features.Auth.VerifyEmail;
using ECommerce.Application.Features.Auth.Refresh;
using ECommerce.Application.Features.Auth.Logout;
using ECommerce.Application.Features.Auth.Register;
using ECommerce.Application.Features.Auth.Google;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IRegistrationService _registrationService;
    private readonly IGoogleAuthService _googleAuthService;
    private readonly ILoginService _loginService;
    private readonly IVerifyEmailService _verifyEmailService;
    private readonly ValidationBehavior<VerifyEmailRequest, bool> _verifyEmailValidation;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly ILogoutService _logoutService;
    private readonly ValidationBehavior<LogoutRequest, bool> _logoutPipeline;
    private readonly ValidationBehavior<RegisterRequest, RegisterResponse> _registrationValidation;
    private readonly ValidationBehavior<LoginRequest, LoginResponse> _loginValidation;
    private readonly ValidationBehavior<RefreshRequest, RefreshResponse> _refreshValidation;

    public AuthController(
        IRegistrationService registrationService,
        IGoogleAuthService googleAuthService,
        ILoginService loginService,
        IVerifyEmailService verifyEmailService,
        IRefreshTokenService refreshTokenService,
        ILogoutService logoutService,
        ValidationBehavior<RegisterRequest, RegisterResponse> registrationValidation,
        ValidationBehavior<LoginRequest, LoginResponse> loginValidation,
        ValidationBehavior<RefreshRequest, RefreshResponse> refreshValidation,
        ValidationBehavior<LogoutRequest, bool> logoutPipeline,
        ValidationBehavior<VerifyEmailRequest, bool> verifyEmailValidation)
    {
        _registrationService = registrationService;
        _googleAuthService = googleAuthService;
        _loginService = loginService;
        _verifyEmailService = verifyEmailService;
        _verifyEmailValidation = verifyEmailValidation;
        _refreshTokenService = refreshTokenService;
        _logoutService = logoutService;
        _registrationValidation = registrationValidation;
        _loginValidation = loginValidation;
        _refreshValidation = refreshValidation;
        _logoutPipeline = logoutPipeline;
    }

    [HttpPost("google")]
    [ProducesResponseType(typeof(GoogleAuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Google(GoogleAuthRequest request) => Ok(await _googleAuthService.AuthenticateAsync(request, HttpContext.RequestAborted));

    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var response = await _registrationValidation.HandleAsync(
            request,
            cancellationToken => _registrationService.RegisterAsync(request, cancellationToken),
            HttpContext.RequestAborted);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var response = await _loginValidation.HandleAsync(
            request,
            cancellationToken => _loginService.LoginAsync(request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(typeof(RefreshResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(RefreshRequest request)
    {
        var response = await _refreshValidation.HandleAsync(
            request,
            cancellationToken => _refreshTokenService.RefreshAsync(request, cancellationToken),
            HttpContext.RequestAborted);
        return Ok(response);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout(LogoutRequest request)
    {
        await _logoutPipeline.HandleAsync(
            request,
            async cancellationToken =>
            {
                await _logoutService.LogoutAsync(request, cancellationToken);
                return true;
            },
            HttpContext.RequestAborted);
        return NoContent();
    }

    [Authorize(Policy = AuthorizationPolicies.Customer)]
    [HttpGet("me")]
    public IActionResult Me() => Ok(new
    {
        UserId = User.FindFirst("sub")?.Value,
        Roles = User.FindAll(System.Security.Claims.ClaimTypes.Role).Select(claim => claim.Value)
    });
    [HttpPost("verify-email")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request)
    {
        await _verifyEmailValidation.HandleAsync(request, async cancellationToken =>
        { await _verifyEmailService.VerifyAsync(request, cancellationToken); return true; }, HttpContext.RequestAborted);
        return NoContent();
    }}






