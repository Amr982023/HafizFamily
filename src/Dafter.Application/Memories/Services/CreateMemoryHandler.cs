using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Memories.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Memories;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Memories;

public sealed class CreateMemoryHandler(IUnitOfWork unitOfWork, IClock clock) : ICreateMemoryHandler
{
    public async Task<Result<Guid>> HandleAsync(Guid authorId, int year, int? month, int? day, string title, string body,
        IReadOnlyList<Guid>? imageIds, CancellationToken ct)
    {
        try
        {
            var memory = new Memory(Guid.NewGuid(), year, month, day, title, body, authorId, clock.UtcNow);
            await unitOfWork.Memories.AddMemoryAsync(memory, ct);

            var images = imageIds ?? [];
            var rows = new List<MemoryImage>();
            for (var i = 0; i < Math.Min(images.Count, 20); i++)
                rows.Add(new MemoryImage { Id = Guid.NewGuid(), MemoryId = memory.Id, ImageId = images[i], Position = i });
            if (rows.Count > 0) await unitOfWork.Memories.AddImagesAsync(rows, ct);

            // Until someone picks another one, the cover is the first photo.
            memory.SetCover(images.Count > 0 ? images[0] : null);
            await unitOfWork.SaveChangesAsync(ct);

            await Notifications.Notifier.FanOutAsync(unitOfWork, clock,
                NotificationKind.MemoryNew, "memories",
                $"ذكرى جديدة: {memory.Title}", $"سنة {memory.Year}", memory.Id, authorId, ct);

            return Result<Guid>.Ok(memory.Id);
        }
        catch (Domain.DomainException ex)
        {
            return Result<Guid>.Fail(ex.Code, ex.Message);
        }
    }
}
