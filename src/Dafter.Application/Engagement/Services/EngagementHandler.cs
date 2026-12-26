using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Engagement.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Feed;

namespace Dafter.Application.Engagement;

public sealed class EngagementHandler(IUnitOfWork unitOfWork, IClock clock) : IEngagementHandler
{
    public static ReactionTarget ToReaction(EngagementTarget target) => target switch
    {
        EngagementTarget.Post => ReactionTarget.Post,
        EngagementTarget.Dish => ReactionTarget.Dish,
        _ => ReactionTarget.Memory
    };

    public async Task<IReadOnlyList<CommentDto>> CommentsAsync(EngagementTarget target, Guid targetId, CancellationToken ct)
    {
        var rows = await unitOfWork.Engagement.CommentsAsync(target, targetId, ct);
        return rows.Select(c => new CommentDto(c.Id, c.AuthorName, c.AuthorId, c.Body, c.CreatedAt)).ToList();
    }

    public async Task<Result<Guid>> AddCommentAsync(EngagementTarget target, Guid targetId, Guid authorId, string body, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(body)) return Result<Guid>.Fail("comment.empty", "اكتب تعليق الأول.");
        if (body.Length > 2000) return Result<Guid>.Fail("comment.too_long", "التعليق طويل أوي.");

        var comment = new Comment(Guid.NewGuid(), target, targetId, authorId, body, clock.UtcNow);
        await unitOfWork.Engagement.AddCommentAsync(comment, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(comment.Id);
    }

    /// <summary>Toggles: one reaction per member per item, so a second tap takes it back.</summary>
    public async Task<Result<bool>> ToggleReactionAsync(EngagementTarget target, Guid targetId, Guid memberId, string kind, CancellationToken ct)
    {
        var reactionTarget = ToReaction(target);
        var existing = await unitOfWork.Engagement.FindReactionAsync(reactionTarget, targetId, memberId, ct);

        if (existing is not null)
        {
            unitOfWork.Engagement.RemoveReaction(existing);
            await unitOfWork.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        await unitOfWork.Engagement.AddReactionAsync(new Reaction
        {
            Id = Guid.NewGuid(), Target = reactionTarget, TargetId = targetId,
            MemberId = memberId, Kind = string.IsNullOrWhiteSpace(kind) ? "like" : kind, CreatedAt = clock.UtcNow
        }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<IReadOnlyList<ReactorDto>> ReactorsAsync(EngagementTarget target, Guid targetId, CancellationToken ct)
    {
        var rows = await unitOfWork.Engagement.ReactorsAsync(ToReaction(target), targetId, ct);
        return rows.Select(r => new ReactorDto(r.MemberId, r.FullName)).ToList();
    }
}
