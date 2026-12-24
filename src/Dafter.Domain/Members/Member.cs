namespace Dafter.Domain.Members;

public enum MemberRole { Member = 0, Admin = 1 }

public enum MemberStatus { Inactive = 0, Active = 1 }

/// <summary>
/// A family member. An account exists the moment it is registered, but it authorizes
/// nothing until two gates pass: the email address is proven by OTP, and the single
/// admin activates it.
/// </summary>
public sealed class Member
{
    private Member() { }

    private Member(Guid id, string fullName, string email, string passwordHash, DateTimeOffset now)
    {
        Id = id;
        FullName = fullName;
        Email = email;
        PasswordHash = passwordHash;
        Role = MemberRole.Member;
        Status = MemberStatus.Inactive;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public MemberRole Role { get; private set; }
    public MemberStatus Status { get; private set; }
    public DateTimeOffset? EmailVerifiedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ActivatedAt { get; private set; }
    public Guid? ActivatedBy { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }

    public bool IsEmailVerified => EmailVerifiedAt is not null;
    public bool IsActive => Status == MemberStatus.Active && IsEmailVerified;

    public static Member Register(string fullName, string email, string passwordHash, DateTimeOffset now) =>
        new(Guid.NewGuid(), fullName.Trim(), NormalizeEmail(email), passwordHash, now);

    public static Member CreateAdmin(string fullName, string email, string passwordHash, DateTimeOffset now)
    {
        var admin = new Member(Guid.NewGuid(), fullName.Trim(), NormalizeEmail(email), passwordHash, now)
        {
            Role = MemberRole.Admin,
            Status = MemberStatus.Active,
            EmailVerifiedAt = now,
            ActivatedAt = now
        };
        return admin;
    }

    public void MarkEmailVerified(DateTimeOffset now) => EmailVerifiedAt ??= now;

    public void Activate(Guid activatedBy, DateTimeOffset now)
    {
        if (!IsEmailVerified) throw new DomainException("member.email_not_verified", "The email address must be verified before activation.");
        Status = MemberStatus.Active;
        ActivatedAt = now;
        ActivatedBy = activatedBy;
    }

    public void Deactivate()
    {
        if (Role == MemberRole.Admin) throw new DomainException("member.admin_immutable", "The admin account cannot be deactivated.");
        Status = MemberStatus.Inactive;
    }

    public void ChangePassword(string passwordHash) => PasswordHash = passwordHash;

    public void RecordLogin(DateTimeOffset now) => LastLoginAt = now;

    public void SetPhone(string? phone) => Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
