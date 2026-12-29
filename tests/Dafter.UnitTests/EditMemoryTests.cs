using Dafter.Application.Memories;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>Editing a memory: the writer or the admin, the words, and the photo set.</summary>
public sealed class EditMemoryTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-memory-{Guid.NewGuid():N}").Options);

    private static async Task<(AppDbContext Db, Member Author, Member Other, Member Admin, Guid MemoryId)> SeedAsync()
    {
        var db = NewDb();
        var clock = new TestClock();
        var author = Member.Register("سعاد", "s@dafter.local", "hash", clock.UtcNow);
        var other = Member.Register("هدى", "h@dafter.local", "hash", clock.UtcNow);
        var admin = Member.CreateAdmin("أمين", "a@dafter.local", "hash", clock.UtcNow);
        db.Members.AddRange(author, other, admin);
        await db.SaveChangesAsync();

        var memoryId = (await new MemoriesService(new UnitOfWork(db), new TestClock()).CreateAsync(author.Id, 1987, null, null, "أول لمّة", "في بيت الجد", [Guid.NewGuid(), Guid.NewGuid()], null, default)).Value;

        return (db, author, other, admin, memoryId);
    }

    [Fact]
    public async Task The_writer_can_add_a_photo_and_take_one_away()
    {
        var (db, author, _, _, memoryId) = await SeedAsync();
        var extra = Guid.NewGuid();

        var current = await db.MemoryImages.Where(i => i.MemoryId == memoryId)
            .OrderBy(i => i.Position).Select(i => i.ImageId).ToListAsync();
        var kept = current[0];

        var result = await new MemoriesService(new UnitOfWork(db), new TestClock()).EditAsync(author.Id, false, memoryId, 1987, null, null, "أول لمّة", "في بيت الجد", [kept, extra], null, null, default);

        Assert.True(result.IsSuccess);
        var after = await db.MemoryImages.Where(i => i.MemoryId == memoryId)
            .OrderBy(i => i.Position).Select(i => i.ImageId).ToListAsync();
        Assert.Equal([kept, extra], after);
    }

    [Fact]
    public async Task The_words_and_the_year_change_and_the_photos_stay_when_no_photo_set_is_sent()
    {
        var (db, author, _, _, memoryId) = await SeedAsync();
        var before = await db.MemoryImages.Where(i => i.MemoryId == memoryId).Select(i => i.ImageId).ToListAsync();

        var result = await new MemoriesService(new UnitOfWork(db), new TestClock()).EditAsync(author.Id, false, memoryId, 1988, null, null, "أول لمّة في بيت الجد", "حكاية أطول", null, null, null, default);

        Assert.True(result.IsSuccess);
        var memory = await db.Memories.SingleAsync(m => m.Id == memoryId);
        Assert.Equal(1988, memory.Year);
        Assert.Equal("أول لمّة في بيت الجد", memory.Title);
        Assert.Equal("حكاية أطول", memory.Body);
        Assert.Equal(before, await db.MemoryImages.Where(i => i.MemoryId == memoryId).Select(i => i.ImageId).ToListAsync());
    }

    [Fact]
    public async Task Someone_else_cannot_edit_it_and_the_admin_can()
    {
        var (db, _, other, admin, memoryId) = await SeedAsync();

        var refused = await new MemoriesService(new UnitOfWork(db), new TestClock()).EditAsync(other.Id, false, memoryId, 1987, null, null, "عنوان تاني", "", null, null, null, default);
        Assert.False(refused.IsSuccess);
        Assert.Equal("memory.forbidden", refused.Error!.Code);

        var allowed = await new MemoriesService(new UnitOfWork(db), new TestClock()).EditAsync(admin.Id, true, memoryId, 1987, null, null, "عنوان تاني", "", null, null, null, default);
        Assert.True(allowed.IsSuccess);
    }

    [Fact]
    public async Task A_bad_year_is_refused_and_nothing_changes()
    {
        var (db, author, _, _, memoryId) = await SeedAsync();

        var result = await new MemoriesService(new UnitOfWork(db), new TestClock()).EditAsync(author.Id, false, memoryId, 1200, null, null, "عنوان", "", null, null, null, default);

        Assert.False(result.IsSuccess);
        Assert.Equal("memory.bad_year", result.Error!.Code);
        Assert.Equal(1987, (await db.Memories.SingleAsync(m => m.Id == memoryId)).Year);
    }

    [Fact]
    public async Task The_cover_starts_as_the_first_photo_and_moves_where_it_is_pointed()
    {
        var (db, author, _, _, memoryId) = await SeedAsync();
        var photos = await db.MemoryImages.Where(i => i.MemoryId == memoryId)
            .OrderBy(i => i.Position).Select(i => i.ImageId).ToListAsync();

        Assert.Equal(photos[0], (await db.Memories.SingleAsync(m => m.Id == memoryId)).CoverImageId);

        await new MemoriesService(new UnitOfWork(db), new TestClock()).EditAsync(author.Id, false, memoryId, 1987, null, null, "أول لمّة", "في بيت الجد", photos, null, photos[1], default);

        Assert.Equal(photos[1], (await db.Memories.SingleAsync(m => m.Id == memoryId)).CoverImageId);
    }

    [Fact]
    public async Task Taking_the_cover_photo_away_moves_the_cover_to_the_first_one_left()
    {
        var (db, author, _, _, memoryId) = await SeedAsync();
        var photos = await db.MemoryImages.Where(i => i.MemoryId == memoryId)
            .OrderBy(i => i.Position).Select(i => i.ImageId).ToListAsync();

        // The second photo is the cover, then it is removed.
        await new MemoriesService(new UnitOfWork(db), new TestClock()).EditAsync(author.Id, false, memoryId, 1987, null, null, "أول لمّة", "في بيت الجد", photos, null, photos[1], default);
        await new MemoriesService(new UnitOfWork(db), new TestClock()).EditAsync(author.Id, false, memoryId, 1987, null, null, "أول لمّة", "في بيت الجد", [photos[0]], null, null, default);

        Assert.Equal(photos[0], (await db.Memories.SingleAsync(m => m.Id == memoryId)).CoverImageId);
    }
}
