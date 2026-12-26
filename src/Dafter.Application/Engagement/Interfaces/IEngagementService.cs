using Dafter.Application.Common;
using Dafter.Domain.Feed;

namespace Dafter.Application.Engagement.Interfaces;

/// <summary>One member as a picker shows them: a name, and the birthday the calendar counts from.</summary>
public sealed record MemberChoice(Guid Id, string FullName, DateOnly? BirthDate);

/// <summary>What happens under a post, a dish or a memory: the comments and the reactions.</summary>
public interface IEngagementService
{
    Task<IReadOnlyList<CommentDto>> CommentsAsync(EngagementTarget target, Guid targetId, CancellationToken ct);

    Task<Result<Guid>> AddCommentAsync(EngagementTarget target, Guid targetId, Guid authorId, string body, CancellationToken ct);

    Task<Result<bool>> ToggleReactionAsync(EngagementTarget target, Guid targetId, Guid memberId, string kind, CancellationToken ct);

    Task<IReadOnlyList<ReactorDto>> ReactorsAsync(EngagementTarget target, Guid targetId, CancellationToken ct);
}
