using Dafter.Application.Tree;
using Dafter.Domain.Tree;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

/// <summary>A save carries only what it changed. Saving one field must never wipe another.</summary>
public sealed class TreeEditTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-edit-{Guid.NewGuid():N}").Options);

    private static async Task<(AppDbContext Db, Guid Id)> SeedAsync()
    {
        var db = NewDb();
        var person = new Person(Guid.NewGuid(), "سعاد عبد الحفيظ", null, null, 1950, "البنت الكبيرة");
        person.Update("البنت الكبيرة", "الإسكندرية", "ملاحظة قديمة", null, null, "سيد عبد الله", PersonGender.Female);
        db.People.Add(person);
        await db.SaveChangesAsync();
        return (db, person.Id);
    }

    private static PersonEdit OnlyPhoto(Guid? photo) =>
        new(false, null, false, null, false, null, false, null, true, photo, false, null, false, null);

    private static PersonEdit OnlyGender(PersonGender? gender) =>
        new(false, null, false, null, false, null, false, null, false, null, false, null, true, gender);

    private static PersonEdit OnlySpouse(string? spouse) =>
        new(false, null, false, null, false, null, false, null, false, null, true, spouse, false, null);

    [Fact]
    public async Task Saving_only_the_photo_keeps_the_relation_the_city_the_spouse_and_the_gender()
    {
        var (db, id) = await SeedAsync();
        var photo = Guid.NewGuid();

        var result = await new TreeWriteHandler(new UnitOfWork(db), new TestClock()).UpdateAsync(id, OnlyPhoto(photo), default);
        Assert.True(result.IsSuccess);

        var after = await db.People.SingleAsync(p => p.Id == id);
        Assert.Equal(photo, after.PhotoImageId);
        Assert.Equal("البنت الكبيرة", after.Relation);
        Assert.Equal("الإسكندرية", after.City);
        Assert.Equal("ملاحظة قديمة", after.Note);
        Assert.Equal("سيد عبد الله", after.SpouseName);
        Assert.Equal(PersonGender.Female, after.Gender);
    }

    [Fact]
    public async Task Saving_only_the_gender_keeps_the_photo_and_the_spouse()
    {
        var (db, id) = await SeedAsync();
        var photo = Guid.NewGuid();
        var write = new TreeWriteHandler(new UnitOfWork(db), new TestClock());
        await write.UpdateAsync(id, OnlyPhoto(photo), default);

        await write.UpdateAsync(id, OnlyGender(PersonGender.Male), default);

        var after = await db.People.SingleAsync(p => p.Id == id);
        Assert.Equal(PersonGender.Male, after.Gender);
        Assert.Equal(photo, after.PhotoImageId);
        Assert.Equal("سيد عبد الله", after.SpouseName);
    }

    [Fact]
    public async Task Saving_only_the_spouse_keeps_the_photo_and_the_gender()
    {
        var (db, id) = await SeedAsync();
        var photo = Guid.NewGuid();
        var write = new TreeWriteHandler(new UnitOfWork(db), new TestClock());
        await write.UpdateAsync(id, OnlyPhoto(photo), default);

        await write.UpdateAsync(id, OnlySpouse("سيد عبد الله بك"), default);

        var after = await db.People.SingleAsync(p => p.Id == id);
        Assert.Equal("سيد عبد الله بك", after.SpouseName);
        Assert.Equal(photo, after.PhotoImageId);
        Assert.Equal(PersonGender.Female, after.Gender);
    }

    [Fact]
    public async Task A_field_sent_as_null_is_cleared()
    {
        var (db, id) = await SeedAsync();
        var write = new TreeWriteHandler(new UnitOfWork(db), new TestClock());

        await write.UpdateAsync(id, OnlyPhoto(null), default);

        var after = await db.People.SingleAsync(p => p.Id == id);
        Assert.Null(after.PhotoImageId);
        Assert.Equal("سيد عبد الله", after.SpouseName);
    }
}
