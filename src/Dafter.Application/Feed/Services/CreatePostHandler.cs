using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Feed.Interfaces;

namespace Dafter.Application.Feed;

public sealed class CreatePostHandler(IAppDbContext db, Dafter.Application.Abstractions.IClock clock) : ICreatePostHandler
{
    public async Task<Result<Guid>> HandleAsync(Guid authorId, CreatePostRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Body)) return Result<Guid>.Fail("post.empty", "اكتب حاجة الأول.");
        if (request.Body.Length > 4000) return Result<Guid>.Fail("post.too_long", "المنشور طويل أوي.");

        var post = new Post(Guid.NewGuid(), authorId, request.Body, clock.UtcNow);
        db.Posts.Add(post);

        var images = request.ImageIds ?? [];
        for (var i = 0; i < Math.Min(images.Count, 10); i++)
            db.PostImages.Add(new PostImage { Id = Guid.NewGuid(), PostId = post.Id, ImageId = images[i], Position = i });

        await db.SaveChangesAsync(ct);
        return Result<Guid>.Ok(post.Id);
    }
}
