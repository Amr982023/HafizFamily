using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Auth.Interfaces;

namespace Dafter.Application.Auth;

public sealed class ForgotPasswordHandler(IAppDbContext db, IOtpService otp, IEmailSender email, IClock clock) : IForgotPasswordHandler
{
    /// <summary>
    /// Returns a binding id either way. The response shape must not reveal whether the
    /// address has an account, and the client needs a binding to complete the reset.
    /// </summary>
    public async Task<Result<string>> HandleAsync(ForgotPasswordRequest request, string? ip, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var binding = Guid.NewGuid().ToString("N");
        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalized, ct);

        if (member is null) return Result<string>.Ok(binding);

        var now = clock.UtcNow;
        var (code, hash) = otp.Generate();
        db.OtpCodes.Add(new OtpCode(Guid.NewGuid(), normalized, OtpPurpose.PasswordReset, hash, binding, now, now + AuthRules.OtpLifetime, ip));
        await db.SaveChangesAsync(ct);
        await email.SendAsync(normalized, "كود استعادة الباسورد", $"كودك هو {code}. صالح لمدة ١٠ دقايق.", ct);

        return Result<string>.Ok(binding);
    }
}
