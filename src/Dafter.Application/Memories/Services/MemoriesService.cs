using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Application.Memories.Interfaces;
using Dafter.Domain.Common;
using Dafter.Domain.Memories;
using Dafter.Domain.Notifications;

namespace Dafter.Application.Memories;

/// <summary>
/// The shelf, all of it: what the archive lists, the memories themselves and their photos, the
/// «who is this?» game, and the week's voice story.
/// </summary>
public sealed class MemoriesService(IUnitOfWork unitOfWork, IClock clock) : IMemoriesService
{
    /// <summary>The shelf holds twenty photos and five videos to a memory: photos are small, videos are not.</summary>
    private const int MaxPhotos = 20;
    private const int MaxVideos = 5;
    public async Task<IReadOnlyList<MemoryDto>> ListAsync(Guid viewerId, int? year, int? month, int? day, CancellationToken ct)
    {
        var rows = await unitOfWork.Memories.ListAsync(viewerId, year, month, day, ct);
        return rows.Select(m => new MemoryDto(m.Id, m.Year, m.Month, m.Day, m.Title, m.Body, m.CreatedByName,
            m.ImageIds, m.VideoIds, m.CreatedAt, m.Likes, m.LikedByMe, m.Comments, m.Mine, m.CoverImageId)).ToList();
    }

    public async Task<IReadOnlyList<YearCount>> ArchiveAsync(CancellationToken ct)
    {
        var rows = await unitOfWork.Memories.ArchiveAsync(ct);
        return rows.Select(r => new YearCount(r.Year, r.Count, r.Photos)).ToList();
    }

    public async Task<IReadOnlyList<int>> YearsAsync(CancellationToken ct) => await unitOfWork.Memories.YearsAsync(ct);

    public async Task<IReadOnlyList<GuessGameDto>> GamesAsync(Guid viewerId, CancellationToken ct)
    {
        var rows = await unitOfWork.Memories.GamesAsync(viewerId, ct);
        return rows.Select(g => new GuessGameDto(g.Id, g.ImageId, g.Hint, g.GuessCount, g.Answer, g.Revealed, g.Mine)).ToList();
    }

    public async Task<IReadOnlyList<VoiceStoryDto>> StoriesAsync(CancellationToken ct)
    {
        var rows = await unitOfWork.Memories.StoriesAsync(ct);
        return rows.Select(s => new VoiceStoryDto(s.Id, s.WeekKey, s.Title, s.SpeakerName, s.AudioId, s.DurationSeconds)).ToList();
    }

    public async Task<Result<Guid>> CreateAsync(Guid authorId, int year, int? month, int? day, string title, string body,
        IReadOnlyList<Guid>? imageIds, IReadOnlyList<Guid>? videoIds, CancellationToken ct)
    {
        try
        {
            var memory = new Memory(Guid.NewGuid(), year, month, day, title, body, authorId, clock.UtcNow);
            await unitOfWork.Memories.AddMemoryAsync(memory, ct);

            var images = imageIds ?? [];
            var rows = new List<MemoryImage>();
            for (var i = 0; i < Math.Min(images.Count, MaxPhotos); i++)
                rows.Add(new MemoryImage { Id = Guid.NewGuid(), MemoryId = memory.Id, ImageId = images[i], Position = i });
            if (rows.Count > 0) await unitOfWork.Memories.AddImagesAsync(rows, ct);

            var videos = videoIds ?? [];
            var videoRows = new List<MemoryVideo>();
            for (var i = 0; i < Math.Min(videos.Count, MaxVideos); i++)
                videoRows.Add(new MemoryVideo { Id = Guid.NewGuid(), MemoryId = memory.Id, VideoId = videos[i], Position = i });
            if (videoRows.Count > 0) await unitOfWork.Memories.AddVideosAsync(videoRows, ct);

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

    /// <summary>
    /// The person who wrote a memory, or the admin, can correct it later: the words, the year, and
    /// the photos. Photos arrive as the whole set the screen shows, so removing one removes it.
    /// A null photo list leaves the photos alone.
    /// </summary>
    public async Task<Result<bool>> EditAsync(Guid actorId, bool isAdmin, Guid memoryId, int year, int? month, int? day,
        string title, string body, IReadOnlyList<Guid>? imageIds, IReadOnlyList<Guid>? videoIds, Guid? coverImageId,
        CancellationToken ct)
    {
        var memory = await unitOfWork.Memories.FindMemoryAsync(memoryId, ct);
        if (memory is null) return Result<bool>.Fail("memory.not_found", "الذكرى مش موجودة.");
        if (!isAdmin && memory.CreatedById != actorId)
            return Result<bool>.Fail("memory.forbidden", "مش من حقك تعدّل الذكرى دي.");

        try
        {
            memory.Edit(year, month, day, title, body);
        }
        catch (Domain.DomainException ex)
        {
            return Result<bool>.Fail(ex.Code, ex.Message);
        }

        var current = await unitOfWork.Memories.ImagesAsync(memoryId, ct);
        var photos = current.Select(row => row.ImageId).ToList();

        if (imageIds is not null)
        {
            photos = imageIds.Take(MaxPhotos).Distinct().ToList();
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

        // The videos follow the same rule as the photos: the set sent is the whole set.
        var currentVideos = await unitOfWork.Memories.VideosAsync(memoryId, ct);
        if (videoIds is not null)
        {
            var videos = videoIds.Take(MaxVideos).Distinct().ToList();
            var droppedVideos = currentVideos.Where(row => !videos.Contains(row.VideoId)).ToList();
            if (droppedVideos.Count > 0) unitOfWork.Memories.RemoveVideos(droppedVideos);

            var addedVideos = new List<MemoryVideo>();
            for (var position = 0; position < videos.Count; position++)
            {
                var row = currentVideos.FirstOrDefault(x => x.VideoId == videos[position]);
                if (row is null)
                    addedVideos.Add(new MemoryVideo { Id = Guid.NewGuid(), MemoryId = memoryId, VideoId = videos[position], Position = position });
                else
                    row.Position = position;
            }

            if (addedVideos.Count > 0) await unitOfWork.Memories.AddVideosAsync(addedVideos, ct);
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

    public async Task<Result<bool>> AddImagesAsync(Guid memoryId, IReadOnlyList<Guid> imageIds, CancellationToken ct)
    {
        var memory = await unitOfWork.Memories.FindMemoryAsync(memoryId, ct);
        if (memory is null) return Result<bool>.Fail("memory.not_found", "الذكرى مش موجودة.");

        var wanted = (imageIds ?? []).Where(id => id != Guid.Empty).Distinct().ToList();
        if (wanted.Count == 0) return Result<bool>.Fail("memory.no_images", "اختار صورة الأول.");

        var current = await unitOfWork.Memories.ImagesAsync(memoryId, ct);
        var have = current.Select(row => row.ImageId).ToHashSet();
        // The shelf holds twenty photos to a memory; a photo already on it is not added twice.
        var fresh = wanted.Where(id => !have.Contains(id)).Take(Math.Max(0, 20 - current.Count)).ToList();
        if (fresh.Count == 0) return Result<bool>.Ok(true);

        var position = current.Count == 0 ? 0 : current.Max(row => row.Position) + 1;
        var added = fresh.Select((imageId, index) => new MemoryImage
        {
            Id = Guid.NewGuid(), MemoryId = memoryId, ImageId = imageId, Position = position + index
        }).ToList();
        await unitOfWork.Memories.AddImagesAsync(added, ct);

        // A memory that had no photos takes the first one added as its cover on the shelf.
        if (memory.CoverImageId is null) memory.SetCover(fresh[0]);
        unitOfWork.Memories.Update(memory);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<bool>> AddVideosAsync(Guid memoryId, IReadOnlyList<Guid> videoIds, CancellationToken ct)
    {
        var memory = await unitOfWork.Memories.FindMemoryAsync(memoryId, ct);
        if (memory is null) return Result<bool>.Fail("memory.not_found", "الذكرى مش موجودة.");

        var wanted = (videoIds ?? []).Where(id => id != Guid.Empty).Distinct().ToList();
        if (wanted.Count == 0) return Result<bool>.Fail("memory.no_videos", "اختار فيديو الأول.");

        var current = await unitOfWork.Memories.VideosAsync(memoryId, ct);
        var have = current.Select(row => row.VideoId).ToHashSet();
        var fresh = wanted.Where(id => !have.Contains(id)).Take(Math.Max(0, MaxVideos - current.Count)).ToList();
        if (fresh.Count == 0) return Result<bool>.Ok(true);

        var position = current.Count == 0 ? 0 : current.Max(row => row.Position) + 1;
        var added = fresh.Select((videoId, index) => new MemoryVideo
        {
            Id = Guid.NewGuid(), MemoryId = memoryId, VideoId = videoId, Position = position + index
        }).ToList();
        await unitOfWork.Memories.AddVideosAsync(added, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<Guid>> OpenGameAsync(Guid authorId, Guid imageId, string? hint, CancellationToken ct)
    {
        var game = new GuessGame(Guid.NewGuid(), imageId, hint, authorId, clock.UtcNow);
        await unitOfWork.Memories.AddGameAsync(game, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(game.Id);
    }

    public async Task<Result<bool>> GuessAsync(Guid memberId, Guid gameId, string text, CancellationToken ct)
    {
        var game = await unitOfWork.Memories.FindGameAsync(gameId, ct);
        if (game is null) return Result<bool>.Fail("game.not_found", "اللعبة مش موجودة.");
        if (game.RevealedAt is not null) return Result<bool>.Fail("game.closed", "اللعبة اتكشفت خلاص.");
        if (await unitOfWork.Memories.HasGuessedAsync(gameId, memberId, ct))
            return Result<bool>.Fail("game.one_guess", "عندك تخمين واحد بس.");

        await unitOfWork.Memories.AddGuessAsync(new Guess
        {
            Id = Guid.NewGuid(), GameId = gameId, MemberId = memberId, Text = text.Trim(), CreatedAt = clock.UtcNow
        }, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<bool>.Ok(true);
    }

    public async Task<Result<string>> RevealAsync(Guid actorId, bool isAdmin, Guid gameId, string answer, CancellationToken ct)
    {
        var game = await unitOfWork.Memories.FindGameAsync(gameId, ct);
        if (game is null) return Result<string>.Fail("game.not_found", "اللعبة مش موجودة.");
        if (!isAdmin && game.CreatedById != actorId) return Result<string>.Fail("game.forbidden", "مش من حقك تكشف اللعبة دي.");

        game.Reveal(answer, clock.UtcNow);
        unitOfWork.Memories.UpdateGame(game);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<string>.Ok(answer);
    }

    public async Task<Result<Guid>> AddStoryAsync(Guid speakerId, string weekKey, string title, Guid audioId, int durationSeconds, CancellationToken ct)
    {
        if (durationSeconds <= 0 || durationSeconds > 900) return Result<Guid>.Fail("story.bad_duration", "التسجيل لازم يكون أقل من ١٥ دقيقة.");
        if (await unitOfWork.Memories.AnyStoryInWeekAsync(weekKey, ct))
            return Result<Guid>.Fail("story.exists", "في حكاية للأسبوع ده بالفعل.");

        var story = new VoiceStory(Guid.NewGuid(), weekKey, title, speakerId, audioId, durationSeconds, clock.UtcNow);
        await unitOfWork.Memories.AddStoryAsync(story, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result<Guid>.Ok(story.Id);
    }
}
