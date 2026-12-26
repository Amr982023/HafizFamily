using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Auth.Interfaces;

namespace Dafter.Application.Auth;

public sealed class VerifyEmailHandler(IAppDbContext db, IOtpService otp, IClock clock) : IVerifyEmailHandler
{
    public async Task<Result<MemberProfile>> HandleAsync(VerifyEmailRequest request, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;

        var code = await db.OtpCodes
            .Where(o => o.Email == normalized && o.Purpose == OtpPurpose.SignupVerification && o.BindingId == request.OtpBindingId && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (code is null) return Result<MemberProfile>.Fail("otp.not_found", "Request a new code.");
        if (!code.IsUsable(now)) return Result<MemberProfile>.Fail("otp.expired", "This code has expired or used up its attempts. Request a new one.");
        if (!otp.Matches(request.Code, code.CodeHash))
        {
            code.RegisterFailedAttempt();
            await db.SaveChangesAsync(ct);
            return Result<MemberProfile>.Fail("otp.invalid", "The code is wrong.");
        }

        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalized, ct);
        if (member is null) return Result<MemberProfile>.Fail("auth.not_found", "No account for this email.");

        code.Consume(now);
        member.MarkEmailVerified(now);
        await db.SaveChangesAsync(ct);

        // The admin is the only one who can let them in, so the admin is told.
        await Dafter.Application.Notifications.Notifier.ToAdminsAsync(db, clock,
            Dafter.Domain.Notifications.NotificationKind.MemberPending, "admin",
            $"{member.FullName} مستني تفعيل", member.Email, member.Id, ct);

        return Result<MemberProfile>.Ok(AuthRules.ToProfile(member));
    }
}
