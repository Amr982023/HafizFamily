using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Engagement;

public sealed record CommentDto(Guid Id, string AuthorName, Guid AuthorId, string Body, DateTimeOffset CreatedAt);
public sealed record ReactorDto(Guid MemberId, string Name);
public sealed record MemberChoice(Guid Id, string Name, DateOnly? BirthDate);

public sealed class EngagementHandler(IAppDbContext db, IClock clock)
{
    public static ReactionTarget ToReaction(EngagementTarget target) => target switch
    {
        EngagementTarget.Post => ReactionTarget.Post,
        EngagementTarget.Dish => ReactionTarget.Dish,
        _ => ReactionTarget.Memory
    };

    public async Task<IReadOnlyList<CommentDto>> CommentsAsync(EngagementTarget target, Guid targetId, CancellationToken ct) =>
        await db.Comments.Where(c => c.Target == target && c.TargetId == targetId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDto(c.Id,
                db.Members.Where(m => m.Id == c.AuthorId).Select(m => m.FullName).FirstOrDefault() ?? "",
                c.AuthorId, c.Body, c.CreatedAt))
            .ToListAsync(ct);

    public async Task<Result<Guid>> AddCommentAsync(EngagementTarget target, Guid targetId, Guid authorId, string body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body)) return Result<Guid>.Fail("comment.empty", "اكتب تعليق الأول.");
        if (body.Length > 2000) return Result<Guid>.Fail("comment.too_long", "التعليق طويل أوي.");

        var comment = new Comment(Guid.NewGuid(), target, targetId, authorId, body, clock.UtcNow);
        db.Comments.Add(comment);
        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(comment.Id);
    }

    /// <summary>Toggles: one reaction per member per item, so a second tap takes it back.</summary>
    public async Task<Result<bool>> ToggleReactionAsync(EngagementTarget target, Guid targetId, Guid memberId, string kind, CancellationToken ct)
    {
        var reactionTarget = ToReaction(target);
        var existing = await db.Reactions.FirstOrDefaultAsync(r =>
            r.Target == reactionTarget && r.TargetId == targetId && r.MemberId == memberId, ct);

        if (existing is not null)
        {
            db.Reactions.Remove(existing);
            await db.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        db.Reactions.Add(new Reaction
        {
            Id = Guid.NewGuid(), Target = reactionTarget, TargetId = targetId,
            MemberId = memberId, Kind = string.IsNullOrWhiteSpace(kind) ? "like" : kind, CreatedAt = clock.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<IReadOnlyList<ReactorDto>> ReactorsAsync(EngagementTarget target, Guid targetId, CancellationToken ct)
    {
        var reactionTarget = ToReaction(target);
        return await db.Reactions.Where(r => r.Target == reactionTarget && r.TargetId == targetId)
            .OrderBy(r => r.CreatedAt)
            .Select(r => new ReactorDto(r.MemberId,
                db.Members.Where(m => m.Id == r.MemberId).Select(m => m.FullName).FirstOrDefault() ?? ""))
            .ToListAsync(ct);
    }
}

public sealed class MemberChoices(IAppDbContext db)
{
    public async Task<IReadOnlyList<MemberChoice>> ActiveAsync(CancellationToken ct) =>
        await db.Members.Where(m => m.Status == Domain.Members.MemberStatus.Active)
            .OrderBy(m => m.FullName)
            .Select(m => new MemberChoice(m.Id, m.FullName, m.BirthDate))
            .ToListAsync(ct);
}
