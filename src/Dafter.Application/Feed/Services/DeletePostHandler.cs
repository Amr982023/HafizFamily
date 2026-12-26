using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Feed.Interfaces;

namespace Dafter.Application.Feed;

public sealed class DeletePostHandler(IAppDbContext db, Dafter.Application.Abstractions.IClock clock) : IDeletePostHandler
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
