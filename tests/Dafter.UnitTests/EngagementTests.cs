using Dafter.Application.Common;
using Dafter.Application.Engagement;
using Dafter.Application.Feed;
using Dafter.Application.Kitchen;
using Dafter.Application.Memories;
using Dafter.Domain;
using Dafter.Domain.Feed;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>
/// Likes and comments have to work the same way on a post, a dish and a memory — and the
/// section filters have to bite on the query, not on a list the browser already holds.
/// </summary>
public sealed class EngagementTests
{
    private static (AppDbContext Db, TestClock Clock, Member Amr, Member Salma) NewContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase($"engage-{Guid.NewGuid():N}").Options;
        var db = new AppDbContext(options);
        var clock = new TestClock();
        var amr = Member.CreateAdmin("عمرو", "amr@dafter.local", "hash", clock.UtcNow);
        var salma = Member.CreateAdmin("سلمى", "salma@dafter.local", "hash", clock.UtcNow);
        db.Members.AddRange(amr, salma);
        db.SaveChanges();
        return (db, clock, amr, salma);
    }

    [Fact]
    public async Task Comments_come_back_in_the_order_they_were_written()
    {
        var (db, clock, amr, salma) = NewContext();
        var post = await new FeedService(new UnitOfWork(db), clock).CreatePostAsync(amr.Id, new CreatePostRequest("الغدا", null), default);
        var handler = new EngagementService(new UnitOfWork(db), clock);

        await handler.AddCommentAsync(EngagementTarget.Post, post.Value, salma.Id, "أول تعليق", default);
        clock.UtcNow = clock.UtcNow.AddMinutes(3);
        await handler.AddCommentAsync(EngagementTarget.Post, post.Value, amr.Id, "تاني تعليق", default);

        var comments = await handler.CommentsAsync(EngagementTarget.Post, post.Value, default);
        Assert.Equal(2, comments.Count);
        Assert.Equal("أول تعليق", comments[0].Body);
        Assert.Equal("سلمى", comments[0].AuthorName);
        Assert.Equal("تاني تعليق", comments[1].Body);
    }

    [Fact]
    public async Task A_like_toggles_and_says_who_liked()
    {
        var (db, clock, amr, salma) = NewContext();
        var dish = await new KitchenService(new UnitOfWork(db), clock).AddDishAsync(amr.Id, "كشري", Guid.NewGuid(), null, default);
        var handler = new EngagementService(new UnitOfWork(db), clock);

        Assert.True((await handler.ToggleReactionAsync(EngagementTarget.Dish, dish.Value, salma.Id, "like", default)).Value);
        var reactors = await handler.ReactorsAsync(EngagementTarget.Dish, dish.Value, default);
        Assert.Single(reactors);
        Assert.Equal("سلمى", reactors[0].Name);

        Assert.False((await handler.ToggleReactionAsync(EngagementTarget.Dish, dish.Value, salma.Id, "like", default)).Value);
        Assert.Empty(await handler.ReactorsAsync(EngagementTarget.Dish, dish.Value, default));
    }

    [Fact]
    public async Task Memories_and_dishes_carry_their_own_like_and_comment_counts()
    {
        var (db, clock, amr, salma) = NewContext();
        var memory = await new MemoriesService(new UnitOfWork(db), clock).CreateAsync(amr.Id, 1998, null, null, "أول صورة", "كلام", new List<Guid> { Guid.NewGuid() }, null, default);
        var handler = new EngagementService(new UnitOfWork(db), clock);
        await handler.AddCommentAsync(EngagementTarget.Memory, memory.Value, salma.Id, "الله", default);
        await handler.ToggleReactionAsync(EngagementTarget.Memory, memory.Value, salma.Id, "like", default);

        var list = await new MemoriesService(new UnitOfWork(db), clock).ListAsync(salma.Id, 1998, null, null, default);
        Assert.Single(list);
        Assert.Equal(1, list[0].Likes);
        Assert.Equal(1, list[0].Comments);
        Assert.True(list[0].LikedByMe);
    }

    [Fact]
    public async Task The_feed_filters_by_member_and_by_date_on_the_query()
    {
        var (db, clock, amr, salma) = NewContext();
        var feed = new FeedService(new UnitOfWork(db), clock);
        await new FeedService(new UnitOfWork(db), clock).CreatePostAsync(amr.Id, new CreatePostRequest("من عمرو", null), default);
        clock.UtcNow = new DateTimeOffset(2026, 11, 3, 9, 0, 0, TimeSpan.Zero);
        await new FeedService(new UnitOfWork(db), clock).CreatePostAsync(salma.Id, new CreatePostRequest("من سلمى", null), default);

        Assert.Equal(2, (await feed.ListAsync(amr.Id, 20, null, SectionFilter.None, default)).Count);

        var hers = await feed.ListAsync(amr.Id, 20, null, new SectionFilter(null, null, null, salma.Id), default);
        Assert.Single(hers);
        Assert.Equal("من سلمى", hers[0].Body);

        var november = await feed.ListAsync(amr.Id, 20, null, new SectionFilter(2026, 11, 3, null), default);
        Assert.Single(november);
        Assert.Equal("من سلمى", november[0].Body);
    }

    [Fact]
    public async Task The_kitchen_filters_by_day_and_by_member_across_weeks()
    {
        var (db, clock, amr, salma) = NewContext();
        var kitchen = new KitchenService(new UnitOfWork(db), clock);
        await new KitchenService(new UnitOfWork(db), clock).AddDishAsync(amr.Id, "ملوخية", Guid.NewGuid(), null, default);
        clock.UtcNow = clock.UtcNow.AddDays(-20);
        await new KitchenService(new UnitOfWork(db), clock).AddDishAsync(salma.Id, "بامية", Guid.NewGuid(), null, default);

        var mine = await kitchen.ListAsync(amr.Id, null, new SectionFilter(null, null, null, salma.Id), default);
        Assert.Single(mine);
        Assert.Equal("بامية", mine[0].Name);

        var thatDay = await kitchen.ListAsync(amr.Id, null,
            new SectionFilter(clock.UtcNow.Year, clock.UtcNow.Month, clock.UtcNow.Day, null), default);
        Assert.Single(thatDay);
        Assert.Equal("بامية", thatDay[0].Name);
    }

    [Fact]
    public async Task The_numbers_directory_can_be_narrowed_to_one_person()
    {
        var (db, clock, amr, salma) = NewContext();
        salma.SetPhone("01000000000");
        salma.SetNumbersOptIn(true);
        await db.SaveChangesAsync();

        var reader = new Dafter.Application.Directory.DirectoryService(new UnitOfWork(db), new TestClock());
        Assert.Equal(2, (await reader.NumbersAsync(salma.Id, true, null, default)).Count);
        var one = await reader.NumbersAsync(salma.Id, true, salma.Id, default);
        Assert.Single(one);
        Assert.Equal("سلمى", one[0].Name);
    }
}
