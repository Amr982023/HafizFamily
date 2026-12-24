using Dafter.Application.Abstractions;
using Dafter.Application.Calendar;
using Dafter.Application.Chat;
using Dafter.Application.Directory;
using Dafter.Application.Feed;
using Dafter.Application.Kitchen;
using Dafter.Application.Market;
using Dafter.Application.Memories;
using Dafter.Application.Tree;
using Dafter.Domain;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

public sealed class TestClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
}

public sealed class SectionHandlersTests
{
    private static (AppDbContext Db, TestClock Clock, Member Member) NewContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-{Guid.NewGuid():N}")
            .Options;
        var db = new AppDbContext(options);
        var clock = new TestClock();
        var member = Member.CreateAdmin("أمين", "admin@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(member);
        db.SaveChanges();
        return (db, clock, member);
    }

    [Fact]
    public async Task A_post_comes_back_in_the_feed_with_its_author()
    {
        var (db, clock, member) = NewContext();
        var created = await new CreatePostHandler(db, clock).HandleAsync(member.Id, new CreatePostRequest("لمّة الجمعة", null), default);
        Assert.True(created.IsSuccess);

        var feed = await new FeedReader(db).ListAsync(member.Id, 20, null, default);
        Assert.Single(feed);
        Assert.Equal("لمّة الجمعة", feed[0].Body);
        Assert.Equal("أمين", feed[0].AuthorName);
        Assert.True(feed[0].Mine);
    }

    [Fact]
    public async Task Voting_twice_takes_the_vote_back()
    {
        var (db, clock, member) = NewContext();
        var dishId = (await new AddDishHandler(db, clock).HandleAsync(member.Id, "فتة", Guid.NewGuid(), null, default)).Value;

        var first = await new VoteDishHandler(db, clock).HandleAsync(member.Id, dishId, default);
        var second = await new VoteDishHandler(db, clock).HandleAsync(member.Id, dishId, default);

        Assert.Equal(1, first.Value);
        Assert.Equal(0, second.Value);
    }

    [Fact]
    public async Task A_dish_needs_an_image()
    {
        var (db, clock, member) = NewContext();
        var result = await new AddDishHandler(db, clock).HandleAsync(member.Id, "فتة", Guid.Empty, null, default);
        Assert.False(result.IsSuccess);
        Assert.Equal("dish.image_required", result.Error!.Code);
    }

    [Fact]
    public async Task A_message_can_be_deleted_inside_five_minutes_and_not_after()
    {
        var (db, clock, member) = NewContext();
        var send = new SendMessageHandler(db, clock);
        var delete = new DeleteMessageHandler(db, clock);

        var inside = (await send.HandleAsync(member.Id, "كلام", null, default)).Value;
        clock.UtcNow = clock.UtcNow.AddMinutes(4);
        Assert.True((await delete.HandleAsync(member.Id, false, inside, default)).IsSuccess);

        var outside = (await send.HandleAsync(member.Id, "كلام تاني", null, default)).Value;
        clock.UtcNow = clock.UtcNow.AddMinutes(6);
        var late = await delete.HandleAsync(member.Id, false, outside, default);
        Assert.False(late.IsSuccess);
        Assert.Equal("message.window_closed", late.Error!.Code);
    }

    [Fact]
    public async Task An_admin_delete_of_someone_elses_message_is_logged()
    {
        var (db, clock, admin) = NewContext();
        var other = Member.Register("هدى", "hoda@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(other);
        await db.SaveChangesAsync();

        var messageId = (await new SendMessageHandler(db, clock).HandleAsync(other.Id, "هحط صورة", null, default)).Value;
        var result = await new DeleteMessageHandler(db, clock).HandleAsync(admin.Id, true, messageId, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, await db.ModerationLog.CountAsync());
    }

    [Fact]
    public async Task A_memory_with_an_impossible_year_is_refused()
    {
        var (db, clock, member) = NewContext();
        var result = await new CreateMemoryHandler(db, clock).HandleAsync(member.Id, 1800, "حاجة", "", null, default);
        Assert.False(result.IsSuccess);
        Assert.Equal("memory.bad_year", result.Error!.Code);
    }

    [Fact]
    public async Task An_rsvp_updates_instead_of_duplicating()
    {
        var (db, clock, member) = NewContext();
        var write = new EventWriteHandler(db, clock);
        var eventId = (await write.CreateAsync(member.Id, "لمّة", clock.UtcNow.AddDays(2), "بيتنا", Domain.Calendar.EventKind.Gathering, default)).Value;

        await write.RsvpAsync(member.Id, eventId, Domain.Calendar.RsvpAnswer.Yes, 2, default);
        await write.RsvpAsync(member.Id, eventId, Domain.Calendar.RsvpAnswer.Yes, 5, default);

        var rsvp = await db.Rsvps.SingleAsync();
        Assert.Equal(5, rsvp.Headcount);
    }

    [Fact]
    public async Task A_number_stays_hidden_until_its_owner_opts_in()
    {
        var (db, clock, admin) = NewContext();
        var other = Member.Register("كريم", "karim@dafter.local", "hash", clock.UtcNow);
        other.MarkEmailVerified(clock.UtcNow);
        other.Activate(admin.Id, clock.UtcNow);
        other.SetPhone("01000000000");
        db.Members.Add(other);
        await db.SaveChangesAsync();

        // Not opted in: absent for everyone but the admin, and null for the admin.
        var hiddenForMember = await new DirectoryReader(db).NumbersAsync(false, default);
        Assert.DoesNotContain(hiddenForMember, r => r.MemberId == other.Id);

        var hiddenForAdmin = await new DirectoryReader(db).NumbersAsync(true, default);
        Assert.Null(hiddenForAdmin.Single(r => r.MemberId == other.Id).Phone);

        other.SetNumbersOptIn(true);
        await db.SaveChangesAsync();

        var shown = await new DirectoryReader(db).NumbersAsync(false, default);
        Assert.Equal("01000000000", shown.Single(r => r.MemberId == other.Id).Phone);
    }

    [Fact]
    public async Task Only_the_owner_can_close_their_market_item()
    {
        var (db, clock, admin) = NewContext();
        var other = Member.Register("كريم", "karim2@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(other);
        await db.SaveChangesAsync();

        var write = new MarketWriteHandler(db, clock);
        var itemId = (await write.CreateAsync(other.Id, "طربيزة", null, 2500m, false, null, default)).Value;

        var byOther = await write.SetStatusAsync(admin.Id, false, itemId, Domain.Market.MarketStatus.Closed, default);
        Assert.False(byOther.IsSuccess);
        Assert.Equal("market.forbidden", byOther.Error!.Code);

        var byAdmin = await write.SetStatusAsync(admin.Id, true, itemId, Domain.Market.MarketStatus.Closed, default);
        Assert.True(byAdmin.IsSuccess);
    }

    [Fact]
    public async Task A_person_page_lists_the_children()
    {
        var (db, clock, _) = NewContext();
        var write = new TreeWriteHandler(db, clock);
        var root = (await write.AddAsync("الحاج عبد الحفيظ", null, null, 1928, "الجد", "القاهرة", default)).Value;
        await write.AddAsync("عم محمود", root, null, 1952, "ابن", "الجيزة", default);

        var page = await new TreeReader(db).PersonAsync(root, default);
        Assert.NotNull(page);
        Assert.Single(page!.Children);
        Assert.Equal("عم محمود", page.Children[0].FullName);
    }
}
