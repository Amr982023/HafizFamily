using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Feed;

public sealed record PostDto(Guid Id, Guid AuthorId, string AuthorName, string Body, DateTimeOffset CreatedAt,
    IReadOnlyList<Guid> ImageIds, int Reactions, int Comments, bool Mine, bool LikedByMe);

public sealed record CreatePostRequest(string Body, IReadOnlyList<Guid>? ImageIds);

public sealed class FeedReader(IAppDbContext db)
{
    public async Task<IReadOnlyList<PostDto>> ListAsync(Guid viewerId, int take, DateTimeOffset? before,
        SectionFilter? filter, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 50);
        var query = db.Posts.Where(p => p.DeletedAt == null);
        if (before is not null) query = query.Where(p => p.CreatedAt < before);

        // Filtered on the query, not on a list already in memory.
        if (filter is not null)
        {
            if (filter.MemberId is not null) query = query.Where(p => p.AuthorId == filter.MemberId.Value);
            if (filter.Year is not null) query = query.Where(p => p.CreatedAt.Year == filter.Year.Value);
            if (filter.Month is not null) query = query.Where(p => p.CreatedAt.Month == filter.Month.Value);
            if (filter.Day is not null) query = query.Where(p => p.CreatedAt.Day == filter.Day.Value);
        }

        var posts = await query.OrderByDescending(p => p.CreatedAt).Take(take)
            .Select(p => new
            {
                p.Id, p.AuthorId, p.Body, p.CreatedAt,
                AuthorName = db.Members.Where(m => m.Id == p.AuthorId).Select(m => m.FullName).FirstOrDefault() ?? "",
                ImageIds = db.PostImages.Where(i => i.PostId == p.Id).OrderBy(i => i.Position).Select(i => i.ImageId).ToList(),
                Reactions = db.Reactions.Count(r => r.Target == ReactionTarget.Post && r.TargetId == p.Id),
                Comments = db.Comments.Count(c => c.Target == EngagementTarget.Post && c.TargetId == p.Id),
                LikedByMe = db.Reactions.Any(r => r.Target == ReactionTarget.Post && r.TargetId == p.Id && r.MemberId == viewerId)
            })
            .ToListAsync(ct);

        return posts.Select(p => new PostDto(p.Id, p.AuthorId, p.AuthorName, p.Body, p.CreatedAt,
            p.ImageIds, p.Reactions, p.Comments, p.AuthorId == viewerId, p.LikedByMe)).ToList();
    }
}

public sealed class CreatePostHandler(IAppDbContext db, Dafter.Application.Abstractions.IClock clock)
{
    public async Task<Result<Guid>> HandleAsync(Guid authorId, CreatePostRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Body)) return Result<Guid>.Fail("post.empty", "اكتب حاجة الأول.");
        if (request.Body.Length > 4000) return Result<Guid>.Fail("post.too_long", "المنشور طويل أوي.");

        var post = new Post(Guid.NewGuid(), authorId, request.Body, clock.UtcNow);
        db.Posts.Add(post);

        var images = request.ImageIds ?? [];
        for (var i = 0; i < Math.Min(images.Count, 10); i++)
            db.PostImages.Add(new PostImage { Id = Guid.NewGuid(), PostId = post.Id, ImageId = images[i], Position = i });

        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(post.Id);
    }
}

public sealed class ReactHandler(IAppDbContext db, Dafter.Application.Abstractions.IClock clock)
{
    public async Task<Result<bool>> HandleAsync(Guid memberId, ReactionTarget target, Guid targetId, string kind, CancellationToken ct)
    {
        var existing = await db.Reactions.FirstOrDefaultAsync(r => r.Target == target && r.TargetId == targetId && r.MemberId == memberId, ct);
        if (existing is not null)
        {
            db.Reactions.Remove(existing);
            await db.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        db.Reactions.Add(new Reaction { Id = Guid.NewGuid(), Target = target, TargetId = targetId, MemberId = memberId, Kind = kind, CreatedAt = clock.UtcNow });
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}

public sealed class DeletePostHandler(IAppDbContext db, Dafter.Application.Abstractions.IClock clock)
{
    public async Task<Result<bool>> HandleAsync(Guid actorId, bool isAdmin, Guid postId, CancellationToken ct)
    {
        var post = await db.Posts.FirstOrDefaultAsync(p => p.Id == postId, ct);
        if (post is null) return Result<bool>.Fail("post.not_found", "المنشور مش موجود.");
        if (!isAdmin && post.AuthorId != actorId) return Result<bool>.Fail("post.forbidden", "ده مش منشورك.");

        post.Delete(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
