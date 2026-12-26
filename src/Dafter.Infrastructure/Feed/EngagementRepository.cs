using Dafter.Domain.Feed;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Feed;

public sealed class EngagementRepository(AppDbContext db) : IEngagementRepository
{
    public async Task<IReadOnlyList<CommentRow>> CommentsAsync(EngagementTarget target, Guid targetId, CancellationToken ct) =>
        await db.Comments.Where(c => c.Target == target && c.TargetId == targetId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentRow(c.Id,
                db.Members.Where(m => m.Id == c.AuthorId).Select(m => m.FullName).FirstOrDefault() ?? "",
                c.AuthorId, c.Body, c.CreatedAt))
            .ToListAsync(ct);

    public async Task AddCommentAsync(Comment comment, CancellationToken ct) => await db.Comments.AddAsync(comment, ct);

    public Task<Reaction?> FindReactionAsync(ReactionTarget target, Guid targetId, Guid memberId, CancellationToken ct) =>
        db.Reactions.FirstOrDefaultAsync(r => r.Target == target && r.TargetId == targetId && r.MemberId == memberId, ct);

    public async Task AddReactionAsync(Reaction reaction, CancellationToken ct) => await db.Reactions.AddAsync(reaction, ct);

    public void RemoveReaction(Reaction reaction) => db.Reactions.Remove(reaction);

    public async Task<IReadOnlyList<ReactorRow>> ReactorsAsync(ReactionTarget target, Guid targetId, CancellationToken ct) =>
        await db.Reactions.Where(r => r.Target == target && r.TargetId == targetId)
            .OrderBy(r => r.CreatedAt)
            .Select(r => new ReactorRow(r.MemberId,
                db.Members.Where(m => m.Id == r.MemberId).Select(m => m.FullName).FirstOrDefault() ?? ""))
            .ToListAsync(ct);
}
