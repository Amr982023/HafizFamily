using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed record VerifyEmailRequest(string Email, string Code, string OtpBindingId);
