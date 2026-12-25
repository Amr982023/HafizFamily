namespace Dafter.Domain.Feed;

public sealed class Post
{
    private Post() { }

    public Post(Guid id, Guid authorId, string body, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(body)) throw new DomainException("post.empty", "A post needs words.");
        Id = id;
        AuthorId = authorId;
        Body = body.Trim();
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public void Delete(DateTimeOffset now) => DeletedAt ??= now;
}

public sealed class PostImage
{
    public Guid Id { get; set; }
    public Guid PostId { get; set; }
    public Guid ImageId { get; set; }
    public int Position { get; set; }
}

/// <summary>What a comment or a reaction can hang off. One table serves all three sections.</summary>
public enum EngagementTarget { Post = 0, Dish = 1, Memory = 2 }

public sealed class Comment
{
    private Comment() { }

    public Comment(Guid id, EngagementTarget target, Guid targetId, Guid authorId, string body, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(body)) throw new DomainException("comment.empty", "A comment needs words.");
        Id = id;
        Target = target;
        TargetId = targetId;
        AuthorId = authorId;
        Body = body.Trim();
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public EngagementTarget Target { get; private set; }
    public Guid TargetId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
}

public enum ReactionTarget { Post = 0, Comment = 1, Message = 2, Dish = 3, Memory = 4 }

public sealed class Reaction
{
    public Guid Id { get; set; }
    public ReactionTarget Target { get; set; }
    public Guid TargetId { get; set; }
    public Guid MemberId { get; set; }
    public string Kind { get; set; } = "like";
    public DateTimeOffset CreatedAt { get; set; }
}
