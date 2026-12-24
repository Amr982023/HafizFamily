namespace Dafter.Domain.Auth;

public enum OtpPurpose { SignupVerification = 0, PasswordReset = 1 }

/// <summary>
/// A one-time code, stored hashed. It expires, it is single use, it is bound to the
/// session that requested it, and attempts are counted so guessing is bounded.
/// </summary>
public sealed class OtpCode
{
    private OtpCode() { }

    public OtpCode(Guid id, string email, OtpPurpose purpose, string codeHash, string bindingId,
        DateTimeOffset createdAt, DateTimeOffset expiresAt, string? requestedFromIp)
    {
        Id = id;
        Email = email;
        Purpose = purpose;
        CodeHash = codeHash;
        BindingId = bindingId;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        RequestedFromIp = requestedFromIp;
    }

    public const int MaxAttempts = 5;

    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public OtpPurpose Purpose { get; private set; }
    public string CodeHash { get; private set; } = string.Empty;
    public string BindingId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? ConsumedAt { get; private set; }
    public int Attempts { get; private set; }
    public string? RequestedFromIp { get; private set; }

    public bool IsUsable(DateTimeOffset now) => ConsumedAt is null && ExpiresAt > now && Attempts < MaxAttempts;

    public void RegisterFailedAttempt() => Attempts++;

    public void Consume(DateTimeOffset now)
    {
        if (!IsUsable(now)) throw new DomainException("otp.not_usable", "This code can no longer be used.");
        ConsumedAt = now;
    }
}
