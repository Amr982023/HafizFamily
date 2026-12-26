using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Feed.Interfaces;

namespace Dafter.Application.Feed;

public sealed class FeedReader(IAppDbContext db) : IFeedReader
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
