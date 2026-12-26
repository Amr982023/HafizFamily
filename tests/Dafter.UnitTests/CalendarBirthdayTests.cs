using Dafter.Application.Calendar;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>
/// A birthday lives on the member, not in the events table, so it has to be added to the month
/// view by hand. Without that, picking a month or a day showed nothing for it and the only place a
/// birthday ever appeared was the short «قريبة» list.
/// </summary>
public sealed class CalendarBirthdayTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-birthday-{Guid.NewGuid():N}").Options);

    private static async Task<(AppDbContext Db, TestClock Clock, Member Person)> SeedAsync()
    {
        var db = NewDb();
        var clock = new TestClock();
        var admin = Member.CreateAdmin("أمين", "a@dafter.local", "hash", clock.UtcNow);
        var person = Member.Register("محمود عبد الحفيظ", "m@dafter.local", "hash", clock.UtcNow);
        person.MarkEmailVerified(clock.UtcNow);
        person.Activate(admin.Id, clock.UtcNow);
        person.SetBirthDate(new DateOnly(1952, 3, 8));
        db.Members.AddRange(admin, person);
        await db.SaveChangesAsync();
        return (db, clock, person);
    }

    [Fact]
    public async Task A_birthday_shows_in_the_month_it_falls_in()
    {
        var (db, clock, person) = await SeedAsync();
        var calendar = new CalendarService(new UnitOfWork(db), clock);

        var march = await calendar.MonthAsync(person.Id, 2026, 3, null, null, default);

        var entry = Assert.Single(march, e => e.Kind == "Birthday");
        Assert.Equal(person.Id, entry.Id);
        Assert.Contains("محمود", entry.Title);
        Assert.Equal(8, entry.StartsAt.Day);
        Assert.Equal(74, entry.Turning);
    }

    [Fact]
    public async Task A_birthday_shows_when_the_day_is_picked_too()
    {
        var (db, clock, person) = await SeedAsync();
        var calendar = new CalendarService(new UnitOfWork(db), clock);

        var onTheDay = await calendar.MonthAsync(person.Id, 2026, 3, 8, null, default);
        var nextDay = await calendar.MonthAsync(person.Id, 2026, 3, 9, null, default);

        Assert.Single(onTheDay, e => e.Kind == "Birthday");
        Assert.DoesNotContain(nextDay, e => e.Kind == "Birthday");
    }

    [Fact]
    public async Task Another_month_carries_no_birthday()
    {
        var (db, clock, person) = await SeedAsync();
        var calendar = new CalendarService(new UnitOfWork(db), clock);

        var april = await calendar.MonthAsync(person.Id, 2026, 4, null, null, default);

        Assert.DoesNotContain(april, e => e.Kind == "Birthday");
    }
}
