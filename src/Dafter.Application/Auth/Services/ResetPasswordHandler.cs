using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Auth.Interfaces;

namespace Dafter.Application.Auth;

public sealed class ResetPasswordHandler(IAppDbContext db, IOtpService otp, IPasswordHasher hasher, IClock clock) : IResetPasswordHandler
{
    public async Task<Result<bool>> HandleAsync(ResetPasswordRequest request, CancellationToken ct)
    {
        if (AuthRules.ValidatePassword(request.NewPassword) is { } weak) return Result<bool>.Fail(weak.Code, weak.Message);

        var normalized = AuthRules.Normalize(request.Email);
        var now = clock.UtcNow;

        var code = await db.OtpCodes
            .Where(o => o.Email == normalized && o.Purpose == OtpPurpose.PasswordReset && o.BindingId == request.OtpBindingId && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (code is null) return Result<bool>.Fail("otp.not_found", "Request a new code.");
        if (!code.IsUsable(now)) return Result<bool>.Fail("otp.expired", "This code has expired. Request a new one.");
        if (!otp.Matches(request.Code, code.CodeHash))
        {
            code.RegisterFailedAttempt();
            await db.SaveChangesAsync(ct);
            return Result<bool>.Fail("otp.invalid", "The code is wrong.");
        }

        var member = await db.Members.FirstOrDefaultAsync(m => m.Email == normalized, ct);
        if (member is null) return Result<bool>.Fail("auth.not_found", "No account for this email.");

        code.Consume(now);
        member.ChangePassword(hasher.Hash(request.NewPassword));
        var active = await db.RefreshTokens.Where(r => r.MemberId == member.Id && r.RevokedAt == null).ToListAsync(ct);
        foreach (var token in active) token.Revoke(now);
        await db.SaveChangesAsync(ct);

        return Result<bool>.Ok(true);
    }
}
