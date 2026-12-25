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

/// <summary>What the Google bearer token proved, handed on to the handler.</summary>
public sealed record GoogleSignInRequest(string Email, string? FullName, bool EmailVerified);

/// <summary>A null Session means the account is real but the admin has not let it in yet.</summary>
public sealed record GoogleSignInOutcome(AuthResponse? Session, Guid MemberId, bool Created);

/// <summary>The answer when Google made an account that is still waiting for the admin.</summary>
public sealed record GoogleSignInPending(Guid MemberId, bool Created, string Message);
