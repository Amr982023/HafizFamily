using Dafter.Application.Members;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>The calendar's birthday shortcut writes the member's own date, never an event.</summary>
public sealed class BirthdayTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-birthday-{Guid.NewGuid():N}").Options);

    private static async Task<(AppDbContext Db, TestClock Clock, Member Member)> SeedAsync()
    {
        var db = NewDb();
        var clock = new TestClock();
        var member = Member.Register("سعاد", "s@dafter.local", "hash", clock.UtcNow);
        db.Members.Add(member);
        await db.SaveChangesAsync();
        return (db, clock, member);
    }

    [Fact]
    public async Task The_birthday_lands_on_the_member_and_no_event_is_created()
    {
        var (db, clock, member) = await SeedAsync();

        var result = await new SetBirthdayHandler(new UnitOfWork(db), clock)
            .HandleAsync(member.Id, new DateOnly(1998, 6, 29), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateOnly(1998, 6, 29), (await db.Members.SingleAsync(m => m.Id == member.Id)).BirthDate);
        Assert.Equal(0, await db.Events.CountAsync());
    }

    [Fact]
    public async Task A_second_save_replaces_the_date_instead_of_adding_one()
    {
        var (db, clock, member) = await SeedAsync();
        var handler = new SetBirthdayHandler(new UnitOfWork(db), clock);

        await handler.HandleAsync(member.Id, new DateOnly(1998, 6, 29), default);
        await handler.HandleAsync(member.Id, new DateOnly(1998, 7, 2), default);

        Assert.Equal(new DateOnly(1998, 7, 2), (await db.Members.SingleAsync(m => m.Id == member.Id)).BirthDate);
        Assert.Equal(0, await db.Events.CountAsync());
    }

    [Fact]
    public async Task A_birthday_in_the_future_is_refused()
    {
        var (db, clock, member) = await SeedAsync();
        var tomorrow = DateOnly.FromDateTime(clock.UtcNow.UtcDateTime).AddDays(1);

        var result = await new SetBirthdayHandler(new UnitOfWork(db), clock).HandleAsync(member.Id, tomorrow, default);

        Assert.False(result.IsSuccess);
        Assert.Equal("birthday.bad_date", result.Error!.Code);
        Assert.Null((await db.Members.SingleAsync(m => m.Id == member.Id)).BirthDate);
    }

    [Fact]
    public async Task A_date_before_1900_is_refused()
    {
        var (db, clock, member) = await SeedAsync();

        var result = await new SetBirthdayHandler(new UnitOfWork(db), clock)
            .HandleAsync(member.Id, new DateOnly(1800, 1, 1), default);

        Assert.False(result.IsSuccess);
        Assert.Equal("birthday.bad_date", result.Error!.Code);
    }

    [Fact]
    public async Task An_unknown_member_is_refused()
    {
        var (db, clock, _) = await SeedAsync();

        var result = await new SetBirthdayHandler(new UnitOfWork(db), clock)
            .HandleAsync(Guid.NewGuid(), new DateOnly(1998, 6, 29), default);

        Assert.False(result.IsSuccess);
        Assert.Equal("member.not_found", result.Error!.Code);
    }

    [Fact]
    public async Task A_profile_save_that_does_not_carry_the_birthday_keeps_it()
    {
        var (db, clock, member) = await SeedAsync();
        await new SetBirthdayHandler(new UnitOfWork(db), clock).HandleAsync(member.Id, new DateOnly(1998, 6, 29), default);
        var stored = await db.Members.SingleAsync(m => m.Id == member.Id);
        stored.Apply(new ProfileEdit(false, null, false, null, false, null, false, null));
        stored.SetPhone("01000000001");
        await db.SaveChangesAsync();

        var after = await db.Members.SingleAsync(m => m.Id == member.Id);
        Assert.Equal(new DateOnly(1998, 6, 29), after.BirthDate);
        Assert.Equal("01000000001", after.Phone);
    }

    [Fact]
    public async Task A_profile_save_that_carries_a_birthday_sets_it_and_leaves_the_rest()
    {
        var (db, clock, member) = await SeedAsync();
        var stored = await db.Members.SingleAsync(m => m.Id == member.Id);
        stored.Apply(new ProfileEdit(true, "فرع محمود", false, null, false, null, true, "الجيزة"));
        await db.SaveChangesAsync();

        stored.Apply(new ProfileEdit(false, null, false, null, true, new DateOnly(1990, 2, 3), false, null));
        await db.SaveChangesAsync();

        var after = await db.Members.SingleAsync(m => m.Id == member.Id);
        Assert.Equal(new DateOnly(1990, 2, 3), after.BirthDate);
        Assert.Equal("فرع محمود", after.Branch);
        Assert.Equal("الجيزة", after.City);
    }
}
