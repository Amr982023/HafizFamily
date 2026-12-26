using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed record MemberProfile(Guid Id, string FullName, string Email, string? Phone, MemberRole Role, MemberStatus Status, bool EmailVerified, DateTimeOffset CreatedAt);
