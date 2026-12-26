using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Feed.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Feed;

namespace Dafter.Application.Feed;

public sealed class DeletePostHandler(IUnitOfWork unitOfWork, IClock clock) : IDeletePostHandler
{
    public async Task<Result<bool>> HandleAsync(Guid actorId, bool isAdmin, Guid postId, CancellationToken ct)
    {
        var post = await unitOfWork.Posts.FindPostAsync(postId, ct);
        if (post is null) return Result<bool>.Fail("post.not_found", "المنشور مش موجود.");
        if (!isAdmin && post.AuthorId != actorId) return Result<bool>.Fail("post.forbidden", "ده مش منشورك.");

        post.Delete(clock.UtcNow);
        unitOfWork.Posts.Update(post);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
