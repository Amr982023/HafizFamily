using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed record AuthResponse(MemberProfile Member, string AccessToken, DateTimeOffset AccessExpiresAt, string RefreshToken, DateTimeOffset RefreshExpiresAt);
