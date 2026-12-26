using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Engagement.Interfaces;

public interface IEngagementHandler
{
    Task<IReadOnlyList<CommentDto>> CommentsAsync(EngagementTarget target, Guid targetId, CancellationToken ct);
    Task<Result<Guid>> AddCommentAsync(EngagementTarget target, Guid targetId, Guid authorId, string body, CancellationToken ct);
    Task<Result<bool>> ToggleReactionAsync(EngagementTarget target, Guid targetId, Guid memberId, string kind, CancellationToken ct);
    Task<IReadOnlyList<ReactorDto>> ReactorsAsync(EngagementTarget target, Guid targetId, CancellationToken ct);
}
