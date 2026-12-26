using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

/// <summary>A null Session means the account is real but the admin has not let it in yet.</summary>
public sealed record GoogleSignInOutcome(AuthResponse? Session, Guid MemberId, bool Created);
