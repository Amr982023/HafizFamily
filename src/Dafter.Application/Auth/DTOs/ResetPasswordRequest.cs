using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public sealed record ResetPasswordRequest(string Email, string Code, string OtpBindingId, string NewPassword);
