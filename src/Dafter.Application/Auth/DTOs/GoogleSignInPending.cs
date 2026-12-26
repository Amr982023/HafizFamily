using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

/// <summary>The answer when Google made an account that is still waiting for the admin.</summary>
public sealed record GoogleSignInPending(Guid MemberId, bool Created, string Message);
