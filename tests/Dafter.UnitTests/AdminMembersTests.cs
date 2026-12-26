using Dafter.Application.Admin;
using Dafter.Domain.Feed;
using Dafter.Domain.Members;
using Dafter.Domain.Notifications;
using Dafter.Infrastructure.Caching;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dafter.UnitTests;

/// <summary>The admin dashboard: who is waiting, who is in, and what happens when a request is taken off.</summary>
public sealed class AdminMembersTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-admin-{Guid.NewGuid():N}").Options);

    private static AdminService Deactivate(AppDbContext db) =>
        new(new UnitOfWork(db), new TestClock(), new ResilientCacheService(new FakeDistributedCache(), NullLogger<ResilientCacheService>.Instance));

    private static async Task<(AppDbContext Db, TestClock Clock, Member Admin, Member Waiting)> SeedAsync()
    {
        var db = NewDb();
        var clock = new TestClock();
        var admin = Member.CreateAdmin("أمين", "a@dafter.local", "hash", clock.UtcNow);
        var waiting = Member.Register("يوسف", "y@dafter.local", "hash", clock.UtcNow);
        waiting.MarkEmailVerified(clock.UtcNow);
        db.Members.AddRange(admin, waiting);
        await db.SaveChangesAsync();
        return (db, clock, admin, waiting);
    }

    [Fact]
    public async Task The_pending_list_holds_who_is_waiting_and_says_whether_the_email_is_verified()
    {
        var (db, clock, _, waiting) = await SeedAsync();
        var unverified = Member.Register("منى", "m@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(unverified);
        await db.SaveChangesAsync();

        var pending = await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).PendingAsync(default);

        Assert.Equal(2, pending.Count);
        Assert.True(pending.Single(p => p.Id == waiting.Id).EmailVerified);
        Assert.False(pending.Single(p => p.Id == unverified.Id).EmailVerified);
    }

    [Fact]
    public async Task Someone_who_was_let_in_and_then_stopped_is_not_a_pending_request()
    {
        var (db, clock, admin, waiting) = await SeedAsync();
        waiting.Activate(admin.Id, clock.UtcNow);
        await db.SaveChangesAsync();
        Assert.Empty(await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).PendingAsync(default));

        waiting.Deactivate();
        await db.SaveChangesAsync();

        Assert.Empty(await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).PendingAsync(default));
        Assert.DoesNotContain(await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).ActiveAsync(default), m => m.Id == waiting.Id);
    }

    [Fact]
    public async Task Removing_a_request_that_wrote_nothing_deletes_the_member_and_their_sessions()
    {
        var (db, _, _, waiting) = await SeedAsync();
        db.RefreshTokens.Add(new Dafter.Domain.Auth.RefreshToken(Guid.NewGuid(), waiting.Id, "hash", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(7)));
        await db.SaveChangesAsync();

        var result = await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).RemoveAsync(waiting.Id, default);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.Removed);
        Assert.False(result.Value!.Deactivated);
        Assert.Null(await db.Members.FirstOrDefaultAsync(m => m.Id == waiting.Id));
        Assert.Equal(0, await db.RefreshTokens.CountAsync());
    }

    [Fact]
    public async Task Removing_a_member_who_has_content_stops_them_and_keeps_the_post()
    {
        var (db, clock, admin, waiting) = await SeedAsync();
        waiting.Activate(admin.Id, clock.UtcNow);
        db.Posts.Add(new Post(Guid.NewGuid(), waiting.Id, "كلام من يوسف", clock.UtcNow));
        await db.SaveChangesAsync();

        var result = await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).RemoveAsync(waiting.Id, default);

        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.Removed);
        Assert.True(result.Value!.Deactivated);
        var still = await db.Members.SingleAsync(m => m.Id == waiting.Id);
        Assert.Equal(MemberStatus.Inactive, still.Status);
        Assert.Equal(1, await db.Posts.CountAsync());
    }

    [Fact]
    public async Task The_admin_account_cannot_be_removed_or_stopped()
    {
        var (db, _, admin, _) = await SeedAsync();

        var removed = await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).RemoveAsync(admin.Id, default);
        var stopped = await Deactivate(db).DeactivateAsync(admin.Id, default);

        Assert.Equal("member.admin_immutable", removed.Error!.Code);
        Assert.Equal("member.admin_immutable", stopped.Error!.Code);
        Assert.Equal(MemberStatus.Active, (await db.Members.SingleAsync(m => m.Id == admin.Id)).Status);
    }

    [Fact]
    public async Task Stopping_an_active_member_takes_them_out_of_the_list()
    {
        var (db, clock, admin, waiting) = await SeedAsync();
        waiting.Activate(admin.Id, clock.UtcNow);
        await db.SaveChangesAsync();

        var result = await Deactivate(db).DeactivateAsync(waiting.Id, default);

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain(await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).ActiveAsync(default), m => m.Id == waiting.Id);
        Assert.Equal(MemberStatus.Inactive, (await db.Members.SingleAsync(m => m.Id == waiting.Id)).Status);
    }

    [Fact]
    public async Task Handling_a_request_clears_the_admins_bell_entry()
    {
        var (db, clock, admin, waiting) = await SeedAsync();
        db.Notifications.Add(Notification.Create(admin.Id, NotificationKind.MemberPending, "admin",
            "يوسف مستني تفعيل", waiting.Email, waiting.Id, clock.UtcNow));
        await db.SaveChangesAsync();

        await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).RemoveAsync(waiting.Id, default);

        Assert.Equal(0, await db.Notifications.CountAsync(n => n.Kind == NotificationKind.MemberPending));
    }

    [Fact]
    public async Task The_active_list_carries_the_role_and_the_day_they_were_let_in()
    {
        var (db, clock, admin, waiting) = await SeedAsync();
        waiting.Activate(admin.Id, clock.UtcNow);
        await db.SaveChangesAsync();

        var active = await new AdminService(new UnitOfWork(db), new TestClock(), new NoCache()).ActiveAsync(default);

        Assert.Equal(2, active.Count);
        Assert.Equal("Admin", active.Single(a => a.Id == admin.Id).Role);
        Assert.Equal("Member", active.Single(a => a.Id == waiting.Id).Role);
        Assert.NotNull(active.Single(a => a.Id == waiting.Id).ActivatedAt);
    }
}
