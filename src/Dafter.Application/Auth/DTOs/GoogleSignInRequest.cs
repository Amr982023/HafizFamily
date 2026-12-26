using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

/// <summary>What the Google bearer token proved, handed on to the handler.</summary>
public sealed record GoogleSignInRequest(string Email, string? FullName, bool EmailVerified);
