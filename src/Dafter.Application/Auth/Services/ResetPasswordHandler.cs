using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain.Auth;
using Dafter.Domain.Common;

namespace Dafter.Application.Auth;

public sealed class ResetPasswordHandler(IUnitOfWork unitOfWork, IOtpService otp, IPasswordHasher hasher, IClock clock) : IResetPasswordHandler
{
    public async Task<Result<bool>> HandleAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        if (AuthRules.ValidatePassword(request.NewPassword) is { } weak) return Result<bool>.Fail(weak.Code, weak.Message);

        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;

        var code = await unitOfWork.Auth.FindOtpAsync(normalized, OtpPurpose.PasswordReset, request.OtpBindingId, ct);
        if (code is null) return Result<bool>.Fail("otp.not_found", "Request a new code.");
        if (!code.IsUsable(now)) return Result<bool>.Fail("otp.expired", "This code has expired. Request a new one.");
        if (!otp.Matches(request.Code, code.CodeHash))
        {
            code.RegisterFailedAttempt();
            await unitOfWork.SaveChangesAsync(ct);
            return Result<bool>.Fail("otp.invalid", "The code is wrong.");
        }

        var member = await unitOfWork.Auth.FindMemberByEmailAsync(normalized, ct);
        if (member is null) return Result<bool>.Fail("auth.not_found", "No account for this email.");

        code.Consume(now);
        member.ChangePassword(hasher.Hash(request.NewPassword));
        unitOfWork.Members.Update(member);

        var active = await unitOfWork.Auth.ActiveRefreshTokensAsync(member.Id, ct);
        foreach (var token in active) token.Revoke(now);
        await unitOfWork.SaveChangesAsync(ct);

        return Result<bool>.Ok(true);
    }
}
