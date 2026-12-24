using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed record RegisterRequest(string FullName, string Email, string Password, string? Phone);

public sealed record RegisterResponse(Guid MemberId, string OtpBindingId, string Message);

public sealed record VerifyEmailRequest(string Email, string Code, string OtpBindingId);

public sealed record LoginRequest(string Email, string Password);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Email, string Code, string OtpBindingId, string NewPassword);

public sealed record MemberProfile(Guid Id, string FullName, string Email, string? Phone, MemberRole Role, MemberStatus Status, bool EmailVerified, DateTimeOffset CreatedAt);

public sealed record AuthResponse(MemberProfile Member, string AccessToken, DateTimeOffset AccessExpiresAt, string RefreshToken, DateTimeOffset RefreshExpiresAt);
