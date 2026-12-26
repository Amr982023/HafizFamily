using Dafter.Application.Memories;
using Dafter.Application.Sections;
using Dafter.Domain.Feed;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>A memory's date: the year is required, the month and the day are not, and the
/// filter row only offers years the section really holds.</summary>
public sealed class MemoryDateTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-dates-{Guid.NewGuid():N}").Options);

    private static async Task<(AppDbContext Db, TestClock Clock, Member Author)> SeedAsync()
    {
        var db = NewDb();
        var clock = new TestClock();
        var author = Member.Register("سعاد", "s@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(author);
        await db.SaveChangesAsync();
        return (db, clock, author);
    }

    [Fact]
    public async Task A_memory_keeps_the_month_and_the_day_it_was_given()
    {
        var (db, clock, author) = await SeedAsync();

        var id = (await new CreateMemoryHandler(new UnitOfWork(db), clock)
            .HandleAsync(author.Id, 1987, 3, 14, "عيد ميلاد الجد", "", null, default)).Value;

        var memory = await db.Memories.SingleAsync(m => m.Id == id);
        Assert.Equal(1987, memory.Year);
        Assert.Equal(3, memory.Month);
        Assert.Equal(14, memory.Day);
    }

    [Fact]
    public async Task A_day_without_a_month_is_refused()
    {
        var (db, clock, author) = await SeedAsync();

        var result = await new CreateMemoryHandler(new UnitOfWork(db), clock)
            .HandleAsync(author.Id, 1987, null, 14, "يوم بلا شهر", "", null, default);

        Assert.False(result.IsSuccess);
        Assert.Equal("memory.day_needs_month", result.Error!.Code);
    }

    [Fact]
    public async Task A_day_the_month_does_not_have_is_refused()
    {
        var (db, clock, author) = await SeedAsync();

        var result = await new CreateMemoryHandler(new UnitOfWork(db), clock)
            .HandleAsync(author.Id, 1987, 2, 31, "تلاتين فبراير", "", null, default);

        Assert.False(result.IsSuccess);
        Assert.Equal("memory.bad_day", result.Error!.Code);
    }

    [Fact]
    public async Task Editing_can_take_the_date_back_to_a_bare_year()
    {
        var (db, clock, author) = await SeedAsync();
        var id = (await new CreateMemoryHandler(new UnitOfWork(db), clock)
            .HandleAsync(author.Id, 1987, 3, 14, "عيد ميلاد الجد", "", null, default)).Value;

        var result = await new EditMemoryHandler(new UnitOfWork(db))
            .HandleAsync(author.Id, false, id, 1987, null, null, "عيد ميلاد الجد", "", null, null, default);

        Assert.True(result.IsSuccess);
        var memory = await db.Memories.SingleAsync(m => m.Id == id);
        Assert.Null(memory.Month);
        Assert.Null(memory.Day);
    }

    [Fact]
    public async Task A_memory_that_only_knows_its_year_is_under_that_year_and_under_no_month_or_day()
    {
        var (db, clock, author) = await SeedAsync();
        var create = new CreateMemoryHandler(new UnitOfWork(db), clock);
        var bare = (await create.HandleAsync(author.Id, 1987, null, null, "سنة بس", "", null, default)).Value;
        var dated = (await create.HandleAsync(author.Id, 1987, 3, 14, "يوم محدد", "", null, default)).Value;
        var reader = new MemoryReader(new UnitOfWork(db));

        var yearOnly = await reader.ListAsync(author.Id, 1987, null, null, default);
        Assert.Equal(2, yearOnly.Count);

        var march = await reader.ListAsync(author.Id, 1987, 3, null, default);
        Assert.Equal(new[] { dated }, march.Select(m => m.Id).ToArray());

        var fourteenth = await reader.ListAsync(author.Id, 1987, 3, 14, default);
        Assert.Equal(new[] { dated }, fourteenth.Select(m => m.Id).ToArray());

        var otherYear = await reader.ListAsync(author.Id, 1988, null, null, default);
        Assert.Empty(otherYear);
        Assert.NotEqual(Guid.Empty, bare);
    }

    [Fact]
    public async Task The_filter_offers_the_years_the_memories_really_hold_newest_first()
    {
        var (db, clock, author) = await SeedAsync();
        var create = new CreateMemoryHandler(new UnitOfWork(db), clock);
        await create.HandleAsync(author.Id, 2019, null, null, "قديمة", "", null, default);
        await create.HandleAsync(author.Id, 1998, 6, 29, "أقدم", "", null, default);
        await create.HandleAsync(author.Id, 2024, null, null, "أحدث", "", null, default);

        var years = await new SectionYearsReader(new SectionYearsRepository(db)).HandleAsync("memories", default);

        Assert.Equal(new[] { 2024, 2019, 1998 }, years.Years.ToArray());
    }

    [Fact]
    public async Task A_section_with_nothing_in_it_offers_no_years()
    {
        var (db, _, _) = await SeedAsync();

        var years = await new SectionYearsReader(new SectionYearsRepository(db)).HandleAsync("memories", default);

        Assert.Empty(years.Years);
    }

    [Fact]
    public async Task The_feed_years_come_from_the_posts_that_are_still_there()
    {
        var (db, clock, author) = await SeedAsync();
        var post = new Post(Guid.NewGuid(), author.Id, "كلام", clock.UtcNow.AddYears(-2));
        var gone = new Post(Guid.NewGuid(), author.Id, "كلام قديم", clock.UtcNow.AddYears(-9));
        gone.Delete(clock.UtcNow);
        db.Posts.AddRange(post, gone);
        await db.SaveChangesAsync();

        var years = await new SectionYearsReader(new SectionYearsRepository(db)).HandleAsync("feed", default);

        Assert.Equal(new[] { clock.UtcNow.Year - 2 }, years.Years.ToArray());
    }
}
