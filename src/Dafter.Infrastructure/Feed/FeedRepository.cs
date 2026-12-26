using Dafter.Domain.Feed;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Feed;

public sealed class FeedRepository(AppDbContext db) : GenericRepository<Post>(db), IFeedRepository
{
    public async Task<IReadOnlyList<FeedPostRow>> ListPostsAsync(Guid viewerId, int take, DateTimeOffset? before,
        Guid? memberId, int? year, int? month, int? day, CancellationToken ct)
    {
        var query = db.Posts.Where(p => p.DeletedAt == null);
        if (before is not null) query = query.Where(p => p.CreatedAt < before);
        if (memberId is not null) query = query.Where(p => p.AuthorId == memberId.Value);
        if (year is not null) query = query.Where(p => p.CreatedAt.Year == year.Value);
        if (month is not null) query = query.Where(p => p.CreatedAt.Month == month.Value);
        if (day is not null) query = query.Where(p => p.CreatedAt.Day == day.Value);

        return await query.OrderByDescending(p => p.CreatedAt).Take(take)
            .Select(p => new FeedPostRow(
                p.Id, p.AuthorId,
                db.Members.Where(m => m.Id == p.AuthorId).Select(m => m.FullName).FirstOrDefault() ?? "",
                p.Body, p.CreatedAt,
                db.PostImages.Where(i => i.PostId == p.Id).OrderBy(i => i.Position).Select(i => i.ImageId).ToList(),
                db.Reactions.Count(r => r.Target == ReactionTarget.Post && r.TargetId == p.Id),
                db.Comments.Count(c => c.Target == EngagementTarget.Post && c.TargetId == p.Id),
                db.Reactions.Any(r => r.Target == ReactionTarget.Post && r.TargetId == p.Id && r.MemberId == viewerId)))
            .ToListAsync(ct);
    }

    public Task<Post?> FindPostAsync(Guid postId, CancellationToken ct) =>
        db.Posts.FirstOrDefaultAsync(p => p.Id == postId, ct);

    public void AddImage(PostImage image) => db.PostImages.Add(image);
}
