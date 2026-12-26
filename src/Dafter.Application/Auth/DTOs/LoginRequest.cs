using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed record LoginRequest(string Email, string Password);
