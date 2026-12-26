using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Common;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Auth;

public sealed class VerifyEmailHandler(IUnitOfWork unitOfWork, IOtpService otp, IClock clock) : IVerifyEmailHandler
{
    public async Task<Result<MemberProfile>> HandleAsync(VerifyEmailRequest request, CancellationToken ct)
    {
        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;

        var code = await unitOfWork.Auth.FindOtpAsync(normalized, OtpPurpose.SignupVerification, request.OtpBindingId, ct);
        if (code is null) return Result<MemberProfile>.Fail("otp.not_found", "Request a new code.");
        if (!code.IsUsable(now)) return Result<MemberProfile>.Fail("otp.expired", "This code has expired or used up its attempts. Request a new one.");
        if (!otp.Matches(request.Code, code.CodeHash))
        {
            code.RegisterFailedAttempt();
            await unitOfWork.SaveChangesAsync(ct);
            return Result<MemberProfile>.Fail("otp.invalid", "The code is wrong.");
        }

        var member = await unitOfWork.Auth.FindMemberByEmailAsync(normalized, ct);
        if (member is null) return Result<MemberProfile>.Fail("auth.not_found", "No account for this email.");

        code.Consume(now);
        member.MarkEmailVerified(now);
        unitOfWork.Members.Update(member);
        await unitOfWork.SaveChangesAsync(ct);

        // The admin is the only one who can let them in, so the admin is told.
        await Notifications.Notifier.ToAdminsAsync(unitOfWork, clock,
            NotificationKind.MemberPending, "admin",
            $"{member.FullName} مستني تفعيل", member.Email, member.Id, ct);

        return Result<MemberProfile>.Ok(AuthRules.ToProfile(member));
    }
}
