using System.Security.Claims;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Dafter.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    RegisterHandler register,
    VerifyEmailHandler verifyEmail,
    LoginHandler login,
    RefreshHandler refresh,
    ForgotPasswordHandler forgot,
    ResetPasswordHandler reset,
    MemberProfileReader profiles) : ControllerBase
{
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("register")]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await register.HandleAsync(request, Ip, ct);
        return result.Match<IActionResult>(
            value => Accepted(result.Value),
            error => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Code, detail: error.Message));
    }

    [HttpPost("verify-email")]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
    {
        var result = await verifyEmail.HandleAsync(request, ct);
        return result.Match<IActionResult>(Ok, error => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Code, detail: error.Message));
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await login.HandleAsync(request, ct);
        return result.Match<IActionResult>(Ok, error => Problem(statusCode: StatusCodes.Status401Unauthorized, title: error.Code, detail: error.Message));
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var result = await refresh.HandleAsync(request.RefreshToken, ct);
        return result.Match<IActionResult>(Ok, error => Problem(statusCode: StatusCodes.Status401Unauthorized, title: error.Code, detail: error.Message));
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        var result = await forgot.HandleAsync(request, Ip, ct);
        return Accepted(new
        {
            otpBindingId = result.Value,
            message = "If that address has an account, a code is on its way."
        });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("otp")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct)
    {
        var result = await reset.HandleAsync(request, ct);
        return result.Match<IActionResult>(
            _ => NoContent(),
            error => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Code, detail: error.Message));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();
        var profile = await profiles.GetAsync(id, ct);
        return profile is null ? NotFound() : Ok(profile);
    }
}

public sealed record RefreshRequest(string RefreshToken);
