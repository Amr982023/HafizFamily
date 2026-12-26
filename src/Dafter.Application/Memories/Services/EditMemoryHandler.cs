using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Memories.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Memories;

namespace Dafter.Application.Memories;

/// <summary>
/// The person who wrote a memory, or the admin, can correct it later: the words, the year, and
/// the photos. Photos arrive as the whole set the screen shows, so removing one removes it.
/// A null photo list leaves the photos alone.
/// </summary>
public sealed class EditMemoryHandler(IUnitOfWork unitOfWork) : IEditMemoryHandler
{
    public async Task<Result<bool>> HandleAsync(Guid actorId, bool isAdmin, Guid memoryId, int year, int? month, int? day,
        string title, string body, IReadOnlyList<Guid>? imageIds, Guid? coverImageId, CancellationToken ct)
    {
        var memory = await unitOfWork.Memories.FindMemoryAsync(memoryId, ct);
        if (memory is null) return Result<bool>.Fail("memory.not_found", "الذكرى مش موجودة.");
        if (!isAdmin && memory.CreatedById != actorId)
            return Result<bool>.Fail("memory.forbidden", "مش من حقك تعدّل الذكرى دي.");

        try
        {
            memory.Edit(year, month, day, title, body);
        }
        catch (Dafter.Domain.DomainException ex)
        {
            return Result<bool>.Fail(ex.Code, ex.Message);
        }

        var current = await unitOfWork.Memories.ImagesAsync(memoryId, ct);
        var photos = current.Select(row => row.ImageId).ToList();

        if (imageIds is not null)
        {
            photos = imageIds.Take(20).Distinct().ToList();
            var dropped = current.Where(row => !photos.Contains(row.ImageId)).ToList();
            if (dropped.Count > 0) unitOfWork.Memories.RemoveImages(dropped);

            var added = new List<MemoryImage>();
            for (var position = 0; position < photos.Count; position++)
            {
                var row = current.FirstOrDefault(x => x.ImageId == photos[position]);
                if (row is null)
                    added.Add(new MemoryImage { Id = Guid.NewGuid(), MemoryId = memoryId, ImageId = photos[position], Position = position });
                else
                    row.Position = position;
            }

            if (added.Count > 0) await unitOfWork.Memories.AddImagesAsync(added, ct);
        }

        // The cover is one of the photos. If it was taken away, the first one left takes its place,
        // so the shelf never shows a memory with a blank cover while it still has photos.
        var cover = coverImageId ?? memory.CoverImageId;
        if (cover is null || !photos.Contains(cover.Value))
            cover = photos.Count > 0 ? photos[0] : null;
        memory.SetCover(cover);

        unitOfWork.Memories.Update(memory);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }
}
