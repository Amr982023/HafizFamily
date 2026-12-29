using Dafter.Application.Memories;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>Anyone in the family can put more photos on a memory; the words stay with the writer.</summary>
public sealed class AddMemoryPhotosTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-photos-{Guid.NewGuid():N}").Options);

    private static async Task<(AppDbContext Db, Member Author, Member Other, Guid MemoryId)> SeedAsync(params Guid[] photos)
    {
        var db = NewDb();
        var clock = new TestClock();
        var author = Member.Register("سعاد", "s@dafter.local", "hash", clock.UtcNow);
        var other = Member.Register("هدى", "h@dafter.local", "hash", clock.UtcNow);
        db.Members.AddRange(author, other);
        await db.SaveChangesAsync();

        var memoryId = (await new MemoriesService(new UnitOfWork(db), new TestClock())
            .CreateAsync(author.Id, 1987, null, null, "أول لمّة", "في بيت الجد", photos, null, default)).Value;

        return (db, author, other, memoryId);
    }

    [Fact]
    public async Task A_member_who_did_not_write_it_can_add_a_photo_to_the_end()
    {
        var first = Guid.NewGuid();
        var (db, _, other, memoryId) = await SeedAsync(first);
        var extra = Guid.NewGuid();

        var result = await new MemoriesService(new UnitOfWork(db), new TestClock())
            .AddImagesAsync(memoryId, [extra], default);

        Assert.True(result.IsSuccess);
        var photos = await db.MemoryImages.Where(i => i.MemoryId == memoryId)
            .OrderBy(i => i.Position).Select(i => i.ImageId).ToListAsync();
        Assert.Equal([first, extra], photos);
    }

    [Fact]
    public async Task The_cover_stays_the_one_the_memory_had()
    {
        var first = Guid.NewGuid();
        var (db, _, _, memoryId) = await SeedAsync(first);
        var memory = await db.Memories.FirstAsync(m => m.Id == memoryId);
        Assert.Equal(first, memory.CoverImageId);

        await new MemoriesService(new UnitOfWork(db), new TestClock()).AddImagesAsync(memoryId, [Guid.NewGuid()], default);

        Assert.Equal(first, (await db.Memories.FirstAsync(m => m.Id == memoryId)).CoverImageId);
    }

    [Fact]
    public async Task A_photo_the_memory_already_has_is_not_added_twice()
    {
        var first = Guid.NewGuid();
        var (db, _, _, memoryId) = await SeedAsync(first);

        await new MemoriesService(new UnitOfWork(db), new TestClock()).AddImagesAsync(memoryId, [first], default);

        Assert.Equal(1, await db.MemoryImages.CountAsync(i => i.MemoryId == memoryId));
    }

    [Fact]
    public async Task A_memory_that_had_no_photos_takes_the_first_added_one_as_its_cover()
    {
        var (db, _, _, memoryId) = await SeedAsync();
        var added = Guid.NewGuid();

        await new MemoriesService(new UnitOfWork(db), new TestClock()).AddImagesAsync(memoryId, [added], default);

        Assert.Equal(added, (await db.Memories.FirstAsync(m => m.Id == memoryId)).CoverImageId);
    }

    [Fact]
    public async Task A_memory_holds_twenty_photos_and_no_more()
    {
        var photos = Enumerable.Range(0, 18).Select(_ => Guid.NewGuid()).ToArray();
        var (db, _, _, memoryId) = await SeedAsync(photos);

        await new MemoriesService(new UnitOfWork(db), new TestClock())
            .AddImagesAsync(memoryId, [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()], default);

        Assert.Equal(20, await db.MemoryImages.CountAsync(i => i.MemoryId == memoryId));
    }

    [Fact]
    public async Task A_memory_that_is_not_there_is_refused()
    {
        var (db, _, _, _) = await SeedAsync();

        var result = await new MemoriesService(new UnitOfWork(db), new TestClock())
            .AddImagesAsync(Guid.NewGuid(), [Guid.NewGuid()], default);

        Assert.False(result.IsSuccess);
        Assert.Equal("memory.not_found", result.Error!.Code);
    }
}
