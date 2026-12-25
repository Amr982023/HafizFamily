namespace Dafter.Domain.Tree;

/// <summary>Which of the two the person is. Only the wording around them depends on it:
/// «زوجته» or «زوجها». Unknown is a real answer, and then the spouse is named without it.</summary>
public enum PersonGender { Male = 0, Female = 1 }

/// <summary>A person in the tree. A member may be linked to a person; the tree also holds
/// people who are not on the site (grandparents, children, in-laws).</summary>
public sealed class Person
{
    private Person() { }

    public Person(Guid id, string fullName, Guid? memberId, Guid? parentPersonId, int? birthYear, string? relation)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new DomainException("person.name_required", "A person needs a name.");
        Id = id;
        FullName = fullName.Trim();
        MemberId = memberId;
        ParentPersonId = parentPersonId;
        BirthYear = birthYear;
        Relation = relation;
    }

    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public Guid? MemberId { get; private set; }
    public Guid? ParentPersonId { get; private set; }
    public int? BirthYear { get; private set; }
    public int? DeathYear { get; private set; }
    public string? Relation { get; private set; }
    public string? City { get; private set; }
    public string? Note { get; private set; }

    /// <summary>The husband or wife, by name. In-laws are not part of the blood tree, so they do
    /// not get a node of their own: the name lives on the person they married.</summary>
    public string? SpouseName { get; private set; }

    public PersonGender? Gender { get; private set; }

    /// <summary>The person's face in the tree. Empty means the tree draws their initials instead.</summary>
    public Guid? PhotoImageId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void Update(string? relation, string? city, string? note, int? deathYear,
        Guid? photoImageId = null, string? spouseName = null, PersonGender? gender = null)
    {
        Relation = relation;
        City = city;
        Note = note;
        DeathYear = deathYear;
        PhotoImageId = photoImageId;
        SpouseName = spouseName;
        Gender = gender;
    }

    /// <summary>Applies only the fields the save carried. Everything else stays as it was.</summary>
    public void Apply(PersonEdit edit)
    {
        if (edit.HasRelation) Relation = edit.Relation;
        if (edit.HasCity) City = edit.City;
        if (edit.HasNote) Note = edit.Note;
        if (edit.HasDeathYear) DeathYear = edit.DeathYear;
        if (edit.HasPhotoImageId) PhotoImageId = edit.PhotoImageId;
        if (edit.HasSpouseName) SpouseName = edit.SpouseName;
        if (edit.HasGender) Gender = edit.Gender;
    }

    /// <summary>Corrects every field at once, the name and the parent included. Used by the bulk import.</summary>
    public void Edit(string fullName, Guid? parentPersonId, int? birthYear, int? deathYear,
        string? relation, string? spouseName, PersonGender? gender, string? city, string? note,
        Guid? photoImageId, Guid? memberId)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new DomainException("person.name_required", "A person needs a name.");
        FullName = fullName.Trim();
        ParentPersonId = parentPersonId;
        BirthYear = birthYear;
        DeathYear = deathYear;
        Relation = relation;
        SpouseName = spouseName;
        Gender = gender;
        City = city;
        Note = note;
        PhotoImageId = photoImageId;
        MemberId = memberId;
    }
}

/// <summary>What a save actually sent. A field that is not in it keeps the value the site has,
/// so saving a photo cannot quietly wipe a relation, a spouse or a gender.</summary>
public sealed record PersonEdit(
    bool HasRelation, string? Relation,
    bool HasCity, string? City,
    bool HasNote, string? Note,
    bool HasDeathYear, int? DeathYear,
    bool HasPhotoImageId, Guid? PhotoImageId,
    bool HasSpouseName, string? SpouseName,
    bool HasGender, PersonGender? Gender);

/// <summary>A member's proposal, waiting for the admin. Never applied directly.</summary>
public sealed class TreeSuggestion
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public Guid? PersonId { get; set; }
    public string Payload { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public Guid? ReviewedBy { get; set; }
    public bool Accepted { get; set; }
}
