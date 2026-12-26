using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Feed.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Feed;

namespace Dafter.Application.Feed;

public sealed class FeedService(IUnitOfWork unitOfWork, IClock clock) : IFeedService
{
    public async Task<IReadOnlyList<PostDto>> ListAsync(Guid viewerId, int take, DateTimeOffset? before,
        SectionFilter? filter, CancellationToken ct)
    {
        take = Math.Clamp(take, 1, 50);

        // Filtered and paged in the database, not on a list already in memory.
        var rows = await unitOfWork.Posts.ListPostsAsync(viewerId, take, before,
            filter?.MemberId, filter?.Year, filter?.Month, filter?.Day, ct);

        return rows.Select(p => new PostDto(p.Id, p.AuthorId, p.AuthorName, p.Body, p.CreatedAt,
            p.ImageIds, p.Reactions, p.Comments, p.AuthorId == viewerId, p.LikedByMe)).ToList();
    }

    public async Task<Result<Guid>> CreatePostAsync(Guid authorId, CreatePostRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Body)) return Result<Guid>.Fail("post.empty", "اكتب حاجة الأول.");
        if (request.Body.Length > 4000) return Result<Guid>.Fail("post.too_long", "المنشور طويل أوي.");

        var post = new Post(Guid.NewGuid(), authorId, request.Body, clock.UtcNow);
        await unitOfWork.Repository<Post>().AddAsync(post, ct);

        var images = request.ImageIds ?? [];
        for (var i = 0; i < Math.Min(images.Count, 10); i++)
            unitOfWork.Posts.AddImage(new PostImage { Id = Guid.NewGuid(), PostId = post.Id, ImageId = images[i], Position = i });

        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(post.Id);
    }

    public async Task<Result<bool>> DeletePostAsync(Guid actorId, bool isAdmin, Guid postId, CancellationToken ct)
    {
        var post = await unitOfWork.Posts.FindPostAsync(postId, ct);
        if (post is null) return Result<bool>.Fail("post.not_found", "المنشور مش موجود.");
        if (!isAdmin && post.AuthorId != actorId) return Result<bool>.Fail("post.forbidden", "ده مش منشورك.");

        post.Delete(clock.UtcNow);
        unitOfWork.Posts.Update(post);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> ReactAsync(Guid memberId, ReactionTarget target, Guid targetId, string kind, CancellationToken ct)
    {
        var reactions = unitOfWork.Repository<Reaction>();
        var existing = await reactions.FindByAsync(r => r.Target == target && r.TargetId == targetId && r.MemberId == memberId, ct);
        if (existing is not null)
        {
            reactions.Remove(existing);
            await unitOfWork.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        await reactions.AddAsync(new Reaction { Id = Guid.NewGuid(), Target = target, TargetId = targetId, MemberId = memberId, Kind = kind, CreatedAt = clock.UtcNow }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
