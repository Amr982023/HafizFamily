namespace Dafter.Domain.Memories;

public sealed class Memory
{
    private Memory() { }

    public Memory(Guid id, int year, int? month, int? day, string title, string body, Guid createdById, DateTimeOffset createdAt)
    {
        CheckDate(year, month, day);
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("memory.title_required", "A memory needs a title.");
        Id = id;
        Year = year;
        Month = month;
        Day = day;
        Title = title.Trim();
        Body = body?.Trim() ?? string.Empty;
        CreatedById = createdById;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public int Year { get; private set; }

    /// <summary>The month and the day are optional: often he remembers the year and nothing more.
    /// A memory without them belongs to its year and to no month or day.</summary>
    public int? Month { get; private set; }

    public int? Day { get; private set; }

    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public Guid CreatedById { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>The photo on the notebook's cover on the shelf. Always one of the memory's photos.</summary>
    public Guid? CoverImageId { get; private set; }

    /// <summary>Points the cover at one of the photos, or at nothing when there are none.</summary>
    public void SetCover(Guid? imageId) => CoverImageId = imageId;

    /// <summary>Corrects the memory in place. The photos live beside it and are edited separately.</summary>
    public void Edit(int year, int? month, int? day, string title, string body)
    {
        CheckDate(year, month, day);
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("memory.title_required", "A memory needs a title.");
        Year = year;
        Month = month;
        Day = day;
        Title = title.Trim();
        Body = body?.Trim() ?? string.Empty;
    }

    /// <summary>A day is only a date when it has a month, and it has to exist in that month.</summary>
    private static void CheckDate(int year, int? month, int? day)
    {
        if (year < 1900 || year > 2100) throw new DomainException("memory.bad_year", "السنة مش مظبوطة.");
        if (month is < 1 or > 12) throw new DomainException("memory.bad_month", "الشهر مش مظبوط.");
        if (day is null) return;
        if (month is null) throw new DomainException("memory.day_needs_month", "لو كتبت اليوم، اكتب الشهر كمان.");
        if (day < 1 || day > DateTime.DaysInMonth(year, month.Value))
            throw new DomainException("memory.bad_day", "اليوم ده مش موجود في الشهر ده.");
    }
}

public sealed class MemoryImage
{
    public Guid Id { get; set; }
    public Guid MemoryId { get; set; }
    public Guid ImageId { get; set; }
    public int Position { get; set; }
}

/// <summary>A video beside the photos on a memory. The bytes live on the server's disk, not here.</summary>
public sealed class MemoryVideo
{
    public Guid Id { get; set; }
    public Guid MemoryId { get; set; }
    public Guid VideoId { get; set; }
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
