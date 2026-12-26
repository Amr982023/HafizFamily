using Dafter.Application.Common;
using Dafter.Domain;

namespace Dafter.Application.Auth.Interfaces;

/// <summary>
/// Signing in and out of the notebook: signup and its code, login, Google, the refresh chain,
/// the password reset, and the profile the guard reads on every request.
/// </summary>
public interface IAuthService
{
    Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct);

    Task<Result<MemberProfile>> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct);

    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct);

    Task<Result<GoogleSignInOutcome>> GoogleSignInAsync(GoogleSignInRequest request, CancellationToken ct);

    Task<Result<AuthResponse>> RefreshAsync(string refreshToken, CancellationToken ct);

    Task<Result<string>> ForgotPasswordAsync(ForgotPasswordRequest request, string? ip, CancellationToken ct);

    Task<Result<bool>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct);

    Task<MemberProfile?> ProfileAsync(Guid memberId, CancellationToken ct);
}
