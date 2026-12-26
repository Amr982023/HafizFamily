using Dafter.Application.Tree;
using Dafter.Domain.Tree;
using Dafter.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dafter.UnitTests;

public sealed class TreeImportTests
{
    private static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"dafter-tree-{Guid.NewGuid():N}").Options);

    [Fact]
    public async Task A_dictated_family_lands_in_its_generations()
    {
        var db = NewDb();
        var handler = new TreeService(new UnitOfWork(db), new TestClock());

        var outcome = await handler.ImportAsync(new TreeImportRequest(
        [
            new TreeImportPerson(Key: "karim", FullName: "كريم محمود", ParentKey: "mahmoud", Relation: "حفيد", BirthYear: 1994),
            new TreeImportPerson(Key: "grandfather", FullName: "الحاج عبد الحفيظ", Relation: "الجد", Gender: "male", SpouseName: "ست زينب", BirthYear: 1928, DeathYear: 2017),
            new TreeImportPerson(Key: "mahmoud", FullName: "محمود عبد الحفيظ", ParentKey: "grandfather", Relation: "الابن الكبير", BirthYear: 1952),
            new TreeImportPerson(Key: "huda", FullName: "هدى محمود", ParentKey: "mahmoud", Relation: "حفيدة", BirthYear: 1985),
        ]), default);

        Assert.Empty(outcome.Problems);
        Assert.Equal(4, outcome.Result!.Created);
        Assert.Equal(0, outcome.Result.Updated);

        var people = await db.People.ToListAsync();
        Assert.Equal(4, people.Count);

        var grandfather = people.Single(p => p.FullName == "الحاج عبد الحفيظ");
        var mahmoud = people.Single(p => p.FullName == "محمود عبد الحفيظ");
        var karim = people.Single(p => p.FullName == "كريم محمود");

        Assert.Null(grandfather.ParentPersonId);
        Assert.Equal(grandfather.Id, mahmoud.ParentPersonId);
        Assert.Equal(mahmoud.Id, karim.ParentPersonId);
        Assert.Equal(2017, grandfather.DeathYear);
        Assert.Equal("ست زينب", grandfather.SpouseName);
        Assert.Equal(PersonGender.Male, grandfather.Gender);
    }

    [Fact]
    public async Task Running_the_same_file_again_corrects_instead_of_duplicating()
    {
        var db = NewDb();
        var handler = new TreeService(new UnitOfWork(db), new TestClock());

        var file = new TreeImportRequest(
        [
            new TreeImportPerson(Key: "grandfather", FullName: "الحاج عبد الحفيظ", Relation: "الجد", BirthYear: 1928),
            new TreeImportPerson(Key: "mahmoud", FullName: "محمود عبد الحفيظ", ParentKey: "grandfather", BirthYear: 1952),
        ]);

        await handler.ImportAsync(file, default);
        var second = await handler.ImportAsync(file, default);

        Assert.Equal(0, second.Result!.Created);
        Assert.Equal(0, second.Result.Updated);
        Assert.Equal(2, second.Result.Unchanged);
        Assert.Equal(2, await db.People.CountAsync());

        // A correction lands on the person already there.
        var grandfatherId = (await db.People.SingleAsync(p => p.FullName == "الحاج عبد الحفيظ")).Id;
        var corrected = await handler.ImportAsync(new TreeImportRequest(
        [
            new TreeImportPerson(FullName: "محمود عبد الحفيظ", ParentId: grandfatherId, BirthYear: 1951, City: "الجيزة"),
        ]), default);

        Assert.Equal(1, corrected.Result!.Updated);
        Assert.Equal(2, await db.People.CountAsync());
        Assert.Equal(1951, (await db.People.SingleAsync(p => p.FullName == "محمود عبد الحفيظ")).BirthYear);
    }

    [Fact]
    public async Task A_parent_key_that_is_not_in_the_file_stops_the_whole_import()
    {
        var db = NewDb();
        var outcome = await new TreeService(new UnitOfWork(db), new TestClock()).ImportAsync(new TreeImportRequest(
        [
            new TreeImportPerson(Key: "karim", FullName: "كريم", ParentKey: "nobody"),
            new TreeImportPerson(Key: "huda", FullName: "هدى"),
        ]), default);

        Assert.Null(outcome.Result);
        Assert.Contains(outcome.Problems, p => p.Code == "parent_key_missing" && p.Path == "people[0].parentKey");
        Assert.Empty(await db.People.ToListAsync());
    }

    [Fact]
    public async Task A_loop_in_the_relations_is_refused()
    {
        var db = NewDb();
        var outcome = await new TreeService(new UnitOfWork(db), new TestClock()).ImportAsync(new TreeImportRequest(
        [
            new TreeImportPerson(Key: "a", FullName: "أ", ParentKey: "b"),
            new TreeImportPerson(Key: "b", FullName: "ب", ParentKey: "a"),
        ]), default);

        Assert.Null(outcome.Result);
        Assert.Contains(outcome.Problems, p => p.Code == "cycle");
        Assert.Empty(await db.People.ToListAsync());
    }

    [Fact]
    public async Task A_dry_run_reports_the_work_without_writing_it()
    {
        var db = NewDb();
        var outcome = await new TreeService(new UnitOfWork(db), new TestClock()).ImportAsync(new TreeImportRequest(
            [new TreeImportPerson(Key: "grandfather", FullName: "الحاج عبد الحفيظ")], DryRun: true), default);

        Assert.True(outcome.Result!.DryRun);
        Assert.Equal(1, outcome.Result.Created);
        Assert.Empty(await db.People.ToListAsync());
    }

    [Fact]
    public async Task A_short_file_leaves_what_it_does_not_mention_alone()
    {
        var db = NewDb();
        var handler = new TreeService(new UnitOfWork(db), new TestClock());
        var photo = Guid.NewGuid();

        await handler.ImportAsync(new TreeImportRequest(
        [
            new TreeImportPerson(Key: "grandfather", FullName: "الحاج عبد الحفيظ"),
            new TreeImportPerson(Key: "mahmoud", FullName: "محمود عبد الحفيظ", ParentKey: "grandfather", PhotoImageId: photo, City: "الجيزة", SpouseName: "نوال"),
        ]), default);

        var before = await db.People.SingleAsync(p => p.FullName == "محمود عبد الحفيظ");
        var beforeParent = before.ParentPersonId;
        var beforePhoto = before.PhotoImageId;
        var beforeSpouse = before.SpouseName;
        Assert.Equal(photo, beforePhoto);
        Assert.NotNull(beforeParent);

        // The same man, named again with nothing else: he keeps his place and his photo.
        var outcome = await handler.ImportAsync(new TreeImportRequest(
            [new TreeImportPerson(FullName: "محمود عبد الحفيظ", Relation: "الابن الكبير")]), default);

        var after = await db.People.SingleAsync(p => p.FullName == "محمود عبد الحفيظ");
        Assert.Equal(1, outcome.Result!.Updated);
        Assert.Equal(beforeParent, after.ParentPersonId);
        Assert.Equal(beforePhoto, after.PhotoImageId);
        Assert.Equal(beforeSpouse, after.SpouseName);
        Assert.Equal("نوال", after.SpouseName);
        Assert.Equal("الابن الكبير", after.Relation);
    }

    [Fact]
    public async Task Gender_is_read_from_the_word_and_an_unknown_one_is_refused()
    {
        var db = NewDb();
        var handler = new TreeService(new UnitOfWork(db), new TestClock());

        var bad = await handler.ImportAsync(new TreeImportRequest(
            [new TreeImportPerson(FullName: "سعاد", Gender: "femaleish")]), default);
        Assert.Null(bad.Result);
        Assert.Contains(bad.Problems, p => p.Code == "gender_invalid" && p.Path == "people[0].gender");
        Assert.Empty(await db.People.ToListAsync());

        // The dictation may come in Arabic; both spellings land on the same two values.
        var ok = await handler.ImportAsync(new TreeImportRequest(
        [
            new TreeImportPerson(FullName: "سعاد", Gender: "أنثى"),
            new TreeImportPerson(FullName: "محمود", Gender: "male"),
        ]), default);

        Assert.Empty(ok.Problems);
        Assert.Equal(PersonGender.Female, (await db.People.SingleAsync(p => p.FullName == "سعاد")).Gender);
        Assert.Equal(PersonGender.Male, (await db.People.SingleAsync(p => p.FullName == "محمود")).Gender);
    }
}
