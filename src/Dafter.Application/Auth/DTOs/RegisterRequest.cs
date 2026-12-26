using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed record RegisterRequest(string FullName, string Email, string Password, string? Phone);
