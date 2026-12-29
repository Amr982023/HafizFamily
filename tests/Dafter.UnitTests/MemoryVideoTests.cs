using Dafter.Application.Memories;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>A memory carries videos beside its photos, under the same rules the photos follow.</summary>
public sealed class MemoryVideoTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-videos-{Guid.NewGuid():N}").Options);

    private static async Task<(AppDbContext Db, Member Author, Member Other, Guid MemoryId)> SeedAsync(params Guid[] videos)
    {
        var db = NewDb();
        var clock = new TestClock();
        var author = Member.Register("سعاد", "s@dafter.local", "hash", clock.UtcNow);
        var other = Member.Register("هدى", "h@dafter.local", "hash", clock.UtcNow);
        db.Members.AddRange(author, other);
        await db.SaveChangesAsync();

        var memoryId = (await new MemoriesService(new UnitOfWork(db), new TestClock())
            .CreateAsync(author.Id, 1987, null, null, "أول لمّة", "في بيت الجد", null, videos, default)).Value;

        return (db, author, other, memoryId);
    }

    [Fact]
    public async Task A_video_sent_with_the_memory_is_kept_in_order()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var (db, _, _, memoryId) = await SeedAsync(first, second);

        var videos = await db.MemoryVideos.Where(v => v.MemoryId == memoryId)
            .OrderBy(v => v.Position).Select(v => v.VideoId).ToListAsync();

        Assert.Equal([first, second], videos);
    }

    [Fact]
    public async Task The_shelf_lists_the_videos_beside_the_photos()
    {
        var video = Guid.NewGuid();
        var (db, author, _, memoryId) = await SeedAsync(video);
        var photo = Guid.NewGuid();
        await new MemoriesService(new UnitOfWork(db), new TestClock()).AddImagesAsync(memoryId, [photo], default);

        var listed = (await new MemoriesService(new UnitOfWork(db), new TestClock()).ListAsync(author.Id, null, null, null, default))
            .Single(m => m.Id == memoryId);

        Assert.Equal([video], listed.VideoIds);
        Assert.Equal([photo], listed.ImageIds);
    }

    [Fact]
    public async Task A_member_who_did_not_write_it_can_add_a_video()
    {
        var first = Guid.NewGuid();
        var (db, _, _, memoryId) = await SeedAsync(first);
        var extra = Guid.NewGuid();

        var result = await new MemoriesService(new UnitOfWork(db), new TestClock())
            .AddVideosAsync(memoryId, [extra], default);

        Assert.True(result.IsSuccess);
        var videos = await db.MemoryVideos.Where(v => v.MemoryId == memoryId)
            .OrderBy(v => v.Position).Select(v => v.VideoId).ToListAsync();
        Assert.Equal([first, extra], videos);
    }

    [Fact]
    public async Task A_video_the_memory_already_has_is_not_added_twice()
    {
        var first = Guid.NewGuid();
        var (db, _, _, memoryId) = await SeedAsync(first);

        await new MemoriesService(new UnitOfWork(db), new TestClock()).AddVideosAsync(memoryId, [first], default);

        Assert.Equal(1, await db.MemoryVideos.CountAsync(v => v.MemoryId == memoryId));
    }

    [Fact]
    public async Task A_memory_holds_five_videos_and_no_more()
    {
        var videos = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToArray();
        var (db, _, _, memoryId) = await SeedAsync(videos);

        await new MemoriesService(new UnitOfWork(db), new TestClock())
            .AddVideosAsync(memoryId, [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()], default);

        Assert.Equal(5, await db.MemoryVideos.CountAsync(v => v.MemoryId == memoryId));
    }

    [Fact]
    public async Task An_edit_that_drops_a_video_removes_it()
    {
        var kept = Guid.NewGuid();
        var dropped = Guid.NewGuid();
        var (db, author, _, memoryId) = await SeedAsync(kept, dropped);

        var result = await new MemoriesService(new UnitOfWork(db), new TestClock())
            .EditAsync(author.Id, false, memoryId, 1987, null, null, "أول لمّة", "في بيت الجد", null, [kept], null, default);

        Assert.True(result.IsSuccess);
        var left = await db.MemoryVideos.Where(v => v.MemoryId == memoryId).Select(v => v.VideoId).ToListAsync();
        Assert.Equal([kept], left);
    }

    [Fact]
    public async Task A_video_on_a_memory_that_is_not_there_is_refused()
    {
        var (db, _, _, _) = await SeedAsync();

        var result = await new MemoriesService(new UnitOfWork(db), new TestClock())
            .AddVideosAsync(Guid.NewGuid(), [Guid.NewGuid()], default);

        Assert.False(result.IsSuccess);
        Assert.Equal("memory.not_found", result.Error!.Code);
    }
}
