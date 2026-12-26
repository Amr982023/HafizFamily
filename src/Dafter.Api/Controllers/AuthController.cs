using System.Security.Claims;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

using Dafter.Application.Auth.Interfaces;

namespace Dafter.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IRegisterHandler register,
    IVerifyEmailHandler verifyEmail,
    ILoginHandler login,
    IRefreshHandler refresh,
    IForgotPasswordHandler forgot,
    IResetPasswordHandler reset,
    IMemberProfileReader profiles,
    IGoogleSignInHandler googleSignIn,
    IOptions<GoogleOptions> google) : ControllerBase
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

    /// <summary>
    /// Google sign-in and sign-up in one door. The bearer token is a Google ID token; the
    /// Google scheme has already checked its signature, issuer, audience and expiry, so the
    /// claims here are Google's own word about the person. Signup still ends at the admin.
    /// </summary>
    [HttpPost("google")]
    [EnableRateLimiting("auth")]
    [Authorize(AuthenticationSchemes = GoogleOptions.Scheme)]
    public async Task<IActionResult> Google(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(google.Value.ClientId))
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "auth.google_disabled",
                detail: "Google sign-in is not configured on this server.");

        var email = User.FindFirstValue("email") ?? User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "auth.google_no_email",
                detail: "Google did not share an address, so there is no account to match.");

        var verified = bool.TryParse(User.FindFirstValue("email_verified"), out var confirmed) && confirmed;
        var result = await googleSignIn.HandleAsync(
            new GoogleSignInRequest(email, User.FindFirstValue("name"), verified), ct);

        if (!result.IsSuccess)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: result.Error!.Code, detail: result.Error.Message);

        var outcome = result.Value!;
        if (outcome.Session is { } session) return Ok(session);

        return Accepted(new GoogleSignInPending(outcome.MemberId, outcome.Created,
            outcome.Created
                ? "حسابك اتعمل بجوجل. الأدمن هيفعّله، وبعد كده تدخل عادي."
                : "حسابك مستني تفعيل الأدمن. هيفتح أول ما يفعّله."));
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
