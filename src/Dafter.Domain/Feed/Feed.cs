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

public sealed class Comment
{
    private Comment() { }

    public Comment(Guid id, Guid postId, Guid authorId, string body, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(body)) throw new DomainException("comment.empty", "A comment needs words.");
        Id = id;
        PostId = postId;
        AuthorId = authorId;
        Body = body.Trim();
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid PostId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
}

public enum ReactionTarget { Post = 0, Comment = 1, Message = 2 }

public sealed class Reaction
{
    public Guid Id { get; set; }
    public ReactionTarget Target { get; set; }
    public Guid TargetId { get; set; }
    public Guid MemberId { get; set; }
    public string Kind { get; set; } = "like";
    public DateTimeOffset CreatedAt { get; set; }
}
