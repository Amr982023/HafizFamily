using Dafter.Application.Abstractions;
using Dafter.Application.Auth.Interfaces;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Common;
using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

/// <summary>
/// Signup. The account is created inactive and unverified; the code proves the address,
/// the admin's activation unlocks the site. Two separate gates, neither skippable.
/// </summary>
public sealed class RegisterHandler(IUnitOfWork unitOfWork, IPasswordHasher hasher, IOtpService otp, IEmailSender email, IClock clock) : IRegisterHandler
{
    public async Task<Result<RegisterResponse>> HandleAsync(RegisterRequest request, string? ip, CancellationToken ct)
    {
        if (AuthRules.ValidateEmail(request.Email) is { } emailError) return Result<RegisterResponse>.Fail(emailError.Code, emailError.Message);
        if (AuthRules.ValidatePassword(request.Password) is { } passwordError) return Result<RegisterResponse>.Fail(passwordError.Code, passwordError.Message);
        if (string.IsNullOrWhiteSpace(request.FullName)) return Result<RegisterResponse>.Fail("auth.name_required", "Enter your name.");

        var normalized = AuthRules.Normalize(request.Email);
        if (await unitOfWork.Auth.EmailExistsAsync(normalized, ct))
            return Result<RegisterResponse>.Fail("auth.email_taken", "This email already has an account. Sign in or reset the password.");

        var now = clock.UtcNow;
        var member = Member.Register(request.FullName, normalized, hasher.Hash(request.Password), now);
        member.SetPhone(request.Phone);
        await unitOfWork.Auth.AddMemberAsync(member, ct);

        var (code, hash) = otp.Generate();
        var binding = Guid.NewGuid().ToString("N");
        await unitOfWork.Auth.AddOtpAsync(new OtpCode(Guid.NewGuid(), normalized, OtpPurpose.SignupVerification, hash, binding,
            now, now + AuthRules.OtpLifetime, ip), ct);

        await unitOfWork.SaveChangesAsync(ct);
        await email.SendAsync(normalized, "كود تفعيل حسابك في دفتر العيلة",
            $"كودك هو {code}. صالح لمدة ١٠ دقايق، وبيتستخدم مرة واحدة.", ct);

        return Result<RegisterResponse>.Ok(new RegisterResponse(member.Id, binding,
            "Account created. Check your email for the code, then the admin will activate you."));
    }
}
