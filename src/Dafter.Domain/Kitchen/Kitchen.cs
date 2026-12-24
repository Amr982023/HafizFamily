namespace Dafter.Domain.Kitchen;

public sealed class Dish
{
    private Dish() { }

    public Dish(Guid id, string name, Guid ownerId, Guid imageId, string weekKey, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("dish.name_required", "A dish needs a name.");
        Id = id;
        Name = name.Trim();
        OwnerId = ownerId;
        ImageId = imageId;
        WeekKey = weekKey;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Note { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid ImageId { get; private set; }
    public string WeekKey { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public void Describe(string? note) => Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}

public sealed class DishVote
{
    public Guid Id { get; set; }
    public Guid DishId { get; set; }
    public Guid MemberId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
