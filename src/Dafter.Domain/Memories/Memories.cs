namespace Dafter.Domain.Memories;

public sealed class Memory
{
    private Memory() { }

    public Memory(Guid id, int year, string title, string body, Guid createdById, DateTimeOffset createdAt)
    {
        if (year < 1900 || year > 2100) throw new DomainException("memory.bad_year", "That year does not look right.");
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("memory.title_required", "A memory needs a title.");
        Id = id;
        Year = year;
        Title = title.Trim();
        Body = body?.Trim() ?? string.Empty;
        CreatedById = createdById;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public int Year { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public Guid CreatedById { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
}

public sealed class MemoryImage
{
    public Guid Id { get; set; }
    public Guid MemoryId { get; set; }
    public Guid ImageId { get; set; }
    public int Position { get; set; }
}

/// <summary>The "who is this?" game: an old photo, guesses, then a reveal by the uploader or the admin.</summary>
public sealed class GuessGame
{
    private GuessGame() { }

    public GuessGame(Guid id, Guid imageId, string? hint, Guid createdById, DateTimeOffset openedAt)
    {
        Id = id;
        ImageId = imageId;
        Hint = hint;
        CreatedById = createdById;
        OpenedAt = openedAt;
    }

    public Guid Id { get; private set; }
    public Guid ImageId { get; private set; }
    public string? Hint { get; private set; }
    public Guid CreatedById { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public string? Answer { get; private set; }
    public DateTimeOffset? RevealedAt { get; private set; }

    public void Reveal(string answer, DateTimeOffset now)
    {
        Answer = answer.Trim();
        RevealedAt = now;
    }
}

public sealed class Guess
{
    public Guid Id { get; set; }
    public Guid GameId { get; set; }
    public Guid MemberId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class VoiceStory
{
    private VoiceStory() { }

    public VoiceStory(Guid id, string weekKey, string title, Guid speakerId, Guid audioId, int durationSeconds, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("story.title_required", "A story needs a title.");
        Id = id;
        WeekKey = weekKey;
        Title = title.Trim();
        SpeakerId = speakerId;
        AudioId = audioId;
        DurationSeconds = durationSeconds;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string WeekKey { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public Guid SpeakerId { get; private set; }
    public Guid AudioId { get; private set; }
    public int DurationSeconds { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
