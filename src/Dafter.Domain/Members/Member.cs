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
    public DateTimeOffset? NotificationsSeenAt { get; private set; }

    // Profile the sections read from: tree placement, calendar birthdays, numbers, map.
    public string? Branch { get; private set; }
    public string? Relation { get; private set; }
    public DateOnly? BirthDate { get; private set; }
    public string? City { get; private set; }
    public Guid? AvatarImageId { get; private set; }
    public bool NumbersOptIn { get; private set; }
    public bool MapOptIn { get; private set; }

    public bool IsEmailVerified => EmailVerifiedAt is not null;
    public bool IsActive => Status == MemberStatus.Active && IsEmailVerified;

    /// <summary>False for an account that only ever signs in with Google.</summary>
    public bool HasPassword => !string.IsNullOrEmpty(PasswordHash);

    public static Member Register(string fullName, string email, string passwordHash, DateTimeOffset now) =>
        new(Guid.NewGuid(), fullName.Trim(), NormalizeEmail(email), passwordHash, now);

    /// <summary>
    /// A member who arrived through Google: no password to keep, and Google already proved
    /// the address, so the email gate is behind them. The admin's activation still is not.
    /// </summary>
    public static Member RegisterWithGoogle(string fullName, string email, DateTimeOffset now)
    {
        var member = new Member(Guid.NewGuid(), fullName.Trim(), NormalizeEmail(email), string.Empty, now);
        member.EmailVerifiedAt = now;
        return member;
    }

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

    public void MarkNotificationsSeen(DateTimeOffset now) => NotificationsSeenAt = now;

    public void SetPhone(string? phone) => Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

    /// <summary>A profile save carries only the fields it means to change, so saving a phone number
    /// cannot blank the birthday and saving a birthday cannot blank the city.</summary>
    public void Apply(ProfileEdit edit)
    {
        if (edit.HasBranch) Branch = Clean(edit.Branch);
        if (edit.HasRelation) Relation = Clean(edit.Relation);
        if (edit.HasBirthDate) BirthDate = edit.BirthDate;
        if (edit.HasCity) City = Clean(edit.City);
    }

    /// <summary>The birthday on its own, the field the calendar's «ضيف عيد ميلاد» writes.</summary>
    public void SetBirthDate(DateOnly? birthDate) => BirthDate = birthDate;

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    public void SetNumbersOptIn(bool optIn) => NumbersOptIn = optIn;

    public void SetMapOptIn(bool optIn) => MapOptIn = optIn;

    public void SetAvatar(Guid? imageId) => AvatarImageId = imageId;

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}

/// <summary>Which profile fields a save actually carried. Absent is not the same as empty.</summary>
public sealed record ProfileEdit(
    bool HasBranch, string? Branch,
    bool HasRelation, string? Relation,
    bool HasBirthDate, DateOnly? BirthDate,
    bool HasCity, string? City);
