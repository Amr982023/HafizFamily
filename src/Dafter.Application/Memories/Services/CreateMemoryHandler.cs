using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Memories.Interfaces;

namespace Dafter.Application.Memories;

public sealed class CreateMemoryHandler(IAppDbContext db, IClock clock) : ICreateMemoryHandler
{
    public async Task<Result<Guid>> HandleAsync(Guid authorId, int year, int? month, int? day, string title, string body,
        IReadOnlyList<Guid>? imageIds, CancellationToken ct)
    {
        try
        {
            var memory = new Memory(Guid.NewGuid(), year, month, day, title, body, authorId, clock.UtcNow);
            db.Memories.Add(memory);
            var images = imageIds ?? [];
            for (var i = 0; i < Math.Min(images.Count, 20); i++)
                db.MemoryImages.Add(new MemoryImage { Id = Guid.NewGuid(), MemoryId = memory.Id, ImageId = images[i], Position = i });

            // Until someone picks another one, the cover is the first photo.
            memory.SetCover(images.Count > 0 ? images[0] : null);
            await db.SaveChangesAsync(ct);

            await Dafter.Application.Notifications.Notifier.FanOutAsync(db, clock,
                Dafter.Domain.Notifications.NotificationKind.MemoryNew, "memories",
                $"ذكرى جديدة: {memory.Title}", $"سنة {memory.Year}", memory.Id, authorId, ct);

            return Result<Guid>.Ok(memory.Id);
        }
        catch (Domain.DomainException ex)
        {
            return Result<Guid>.Fail(ex.Code, ex.Message);
        }
    }
}
