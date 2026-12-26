using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed record RegisterResponse(Guid MemberId, string OtpBindingId, string Message);
