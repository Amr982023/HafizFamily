namespace Dafter.Domain.Directory;

public enum TrustCategory { Doctor = 0, Tradesman = 1, Restaurant = 2, Other = 3 }

/// <summary>A recommendation that always names the member who actually used it.</summary>
public sealed class TrustEntry
{
    private TrustEntry() { }

    public TrustEntry(Guid id, TrustCategory category, string name, string? area, string? note, Guid usedByMemberId, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("trust.name_required", "A name is required.");
        Id = id;
        Category = category;
        Name = name.Trim();
        Area = area;
        Note = note;
        UsedByMemberId = usedByMemberId;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public TrustCategory Category { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Area { get; private set; }
    public string? Phone { get; private set; }
    public string? Note { get; private set; }
    public Guid UsedByMemberId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
