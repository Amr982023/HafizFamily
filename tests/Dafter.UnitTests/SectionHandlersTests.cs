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
        var created = await new FeedService(new UnitOfWork(db), clock).CreatePostAsync(member.Id, new CreatePostRequest("لمّة الجمعة", null), default);
        Assert.True(created.IsSuccess);

        var feed = await new FeedService(new UnitOfWork(db), clock).ListAsync(member.Id, 20, null, null, default);
        Assert.Single(feed);
        Assert.Equal("لمّة الجمعة", feed[0].Body);
        Assert.Equal("أمين", feed[0].AuthorName);
        Assert.True(feed[0].Mine);
    }

    [Fact]
    public async Task Voting_twice_takes_the_vote_back()
    {
        var (db, clock, member) = NewContext();
        var dishId = (await new KitchenService(new UnitOfWork(db), clock).AddDishAsync(member.Id, "فتة", Guid.NewGuid(), null, default)).Value;

        var first = await new KitchenService(new UnitOfWork(db), clock).VoteAsync(member.Id, dishId, default);
        var second = await new KitchenService(new UnitOfWork(db), clock).VoteAsync(member.Id, dishId, default);

        Assert.Equal(1, first.Value);
        Assert.Equal(0, second.Value);
    }

    [Fact]
    public async Task A_dish_needs_an_image()
    {
        var (db, clock, member) = NewContext();
        var result = await new KitchenService(new UnitOfWork(db), clock).AddDishAsync(member.Id, "فتة", Guid.Empty, null, default);
        Assert.False(result.IsSuccess);
        Assert.Equal("dish.image_required", result.Error!.Code);
    }

    [Fact]
    public async Task A_message_can_be_deleted_inside_five_minutes_and_not_after()
    {
        var (db, clock, member) = NewContext();
        var send = new ChatService(new UnitOfWork(db), clock);
        var delete = new ChatService(new UnitOfWork(db), clock);

        var inside = (await send.SendAsync(member.Id, "كلام", null, default)).Value;
        clock.UtcNow = clock.UtcNow.AddMinutes(4);
        Assert.True((await delete.DeleteAsync(member.Id, false, inside, default)).IsSuccess);

        var outside = (await send.SendAsync(member.Id, "كلام تاني", null, default)).Value;
        clock.UtcNow = clock.UtcNow.AddMinutes(6);
        var late = await delete.DeleteAsync(member.Id, false, outside, default);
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

        var messageId = (await new ChatService(new UnitOfWork(db), clock).SendAsync(other.Id, "هحط صورة", null, default)).Value;
        var result = await new ChatService(new UnitOfWork(db), clock).DeleteAsync(admin.Id, true, messageId, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, await db.ModerationLog.CountAsync());
    }

    [Fact]
    public async Task A_memory_with_an_impossible_year_is_refused()
    {
        var (db, clock, member) = NewContext();
        var result = await new MemoriesService(new UnitOfWork(db), clock).CreateAsync(member.Id, 1800, null, null, "حاجة", "", null, null, default);
        Assert.False(result.IsSuccess);
        Assert.Equal("memory.bad_year", result.Error!.Code);
    }

    [Fact]
    public async Task An_rsvp_updates_instead_of_duplicating()
    {
        var (db, clock, member) = NewContext();
        var write = new CalendarService(new UnitOfWork(db), clock);
        var eventId = (await write.CreateEventAsync(member.Id, "لمّة", clock.UtcNow.AddDays(2), "بيتنا", Domain.Calendar.EventKind.Gathering, default)).Value;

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

        // Not opted in: hidden from everyone else, and the number is null even for the admin.
        // The owner still sees their own row, so they can tell what is saved and whether it shows.
        var hiddenForMember = await new DirectoryService(new UnitOfWork(db), clock).NumbersAsync(other.Id, false, null, default);
        Assert.Null(hiddenForMember.Single(r => r.MemberId == other.Id).Phone);
        Assert.Single(hiddenForMember);

        var hiddenForAdmin = await new DirectoryService(new UnitOfWork(db), clock).NumbersAsync(admin.Id, true, null, default);
        Assert.Null(hiddenForAdmin.Single(r => r.MemberId == other.Id).Phone);

        other.SetNumbersOptIn(true);
        await db.SaveChangesAsync();

        var shown = await new DirectoryService(new UnitOfWork(db), clock).NumbersAsync(other.Id, false, null, default);
        Assert.Equal("01000000000", shown.Single(r => r.MemberId == other.Id).Phone);
    }

    [Fact]
    public async Task Only_the_owner_can_close_their_market_item()
    {
        var (db, clock, admin) = NewContext();
        var other = Member.Register("كريم", "karim2@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(other);
        await db.SaveChangesAsync();

        var write = new MarketService(new UnitOfWork(db), clock);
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
        var write = new TreeService(new UnitOfWork(db), clock);
        var root = (await write.AddAsync("الحاج عبد الحفيظ", null, null, 1928, "الجد", "القاهرة", null, null, default)).Value;
        await write.AddAsync("عم محمود", root, null, 1952, "ابن", "الجيزة", null, null, default);

        var page = await new TreeService(new UnitOfWork(db), clock).PersonAsync(root, default);
        Assert.NotNull(page);
        Assert.Single(page!.Children);
        Assert.Equal("عم محمود", page.Children[0].FullName);
    }
}

public sealed class NotificationTests
{
    private static (AppDbContext Db, TestClock Clock, Member Admin) NewContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-notify-{Guid.NewGuid():N}")
            .Options;
        var db = new AppDbContext(options);
        var clock = new TestClock();
        var admin = Member.CreateAdmin("أمين", "admin@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(admin);
        db.SaveChanges();
        return (db, clock, admin);
    }

    private static Member ActiveMember(AppDbContext db, TestClock clock, string name, string email)
    {
        var member = Member.Register(name, email, "hash", clock.UtcNow);
        member.MarkEmailVerified(clock.UtcNow);
        member.Activate(Guid.Empty, clock.UtcNow);
        db.Members.Add(member);
        db.SaveChanges();
        return member;
    }

    [Fact]
    public async Task A_reply_notifies_the_person_who_was_replied_to_and_nobody_else()
    {
        var (db, clock, admin) = NewContext();
        var hoda = ActiveMember(db, clock, "هدى", "hoda@dafter.local");
        var send = new Dafter.Application.Chat.ChatService(new UnitOfWork(db), clock);

        var original = (await send.SendAsync(hoda.Id, "مين جاي بكرة؟", null, default)).Value;
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        await send.SendAsync(admin.Id, "أنا جاي", original, default);

        var forHoda = await db.Notifications.CountAsync(n => n.MemberId == hoda.Id);
        var forAdmin = await db.Notifications.CountAsync(n => n.MemberId == admin.Id);

        Assert.Equal(1, forHoda);
        Assert.Equal(0, forAdmin);
        Assert.Equal(Domain.Notifications.NotificationKind.ChatReply, (await db.Notifications.FirstAsync()).Kind);
    }

    [Fact]
    public async Task An_rsvp_notifies_the_organiser()
    {
        var (db, clock, admin) = NewContext();
        var hoda = ActiveMember(db, clock, "هدى", "hoda2@dafter.local");
        var write = new Dafter.Application.Calendar.CalendarService(new UnitOfWork(db), clock);

        var eventId = (await write.CreateEventAsync(admin.Id, "لمّة", clock.UtcNow.AddDays(3), "بيتنا", Domain.Calendar.EventKind.Gathering, default)).Value;
        db.Notifications.RemoveRange(db.Notifications);
        await db.SaveChangesAsync();

        await write.RsvpAsync(hoda.Id, eventId, Domain.Calendar.RsvpAnswer.Yes, 3, default);

        var toOrganiser = await db.Notifications.Where(n => n.MemberId == admin.Id).ToListAsync();
        Assert.Single(toOrganiser);
        Assert.Equal(Domain.Notifications.NotificationKind.RsvpChange, toOrganiser[0].Kind);
        Assert.Contains("هدى", toOrganiser[0].Title);
    }

    [Fact]
    public async Task Unread_is_decided_by_the_members_own_last_seen_marker()
    {
        var (db, clock, admin) = NewContext();
        var reader = new Dafter.Application.Notifications.NotificationsService(new UnitOfWork(db), clock);

        db.Notifications.Add(Domain.Notifications.Notification.Create(admin.Id,
            Domain.Notifications.NotificationKind.MemoryNew, "memories", "ذكرى", null, null, clock.UtcNow));
        await db.SaveChangesAsync();

        var before = await reader.FeedAsync(admin.Id, 20, default);
        Assert.Equal(1, before.Unread);

        await new Dafter.Application.Notifications.NotificationsService(new UnitOfWork(db), clock).MarkSeenAsync(admin.Id, default);

        var after = await reader.FeedAsync(admin.Id, 20, default);
        Assert.Equal(0, after.Unread);
        Assert.Single(after.Items);
    }
}

public sealed class MemoryPhotoOrderTests
{
    [Fact]
    public async Task A_memory_keeps_its_photos_in_the_order_they_were_chosen()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-order-{Guid.NewGuid():N}").Options;
        var db = new AppDbContext(options);
        var clock = new TestClock();
        var author = Member.CreateAdmin("أمين", "order@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(author);
        await db.SaveChangesAsync();

        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var memoryId = (await new MemoriesService(new UnitOfWork(db), clock).CreateAsync(author.Id, 1987, null, null, "أول لمّة", "", ids, null, default)).Value;

        var stored = await db.MemoryImages.Where(i => i.MemoryId == memoryId)
            .OrderBy(i => i.Position).Select(i => i.ImageId).ToListAsync();

        Assert.Equal(ids, stored);
    }
}
