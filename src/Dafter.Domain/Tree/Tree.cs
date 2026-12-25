namespace Dafter.Domain.Tree;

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

    /// <summary>The person's face in the tree. Empty means the tree draws their initials instead.</summary>
    public Guid? PhotoImageId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public void Update(string? relation, string? city, string? note, int? deathYear, Guid? photoImageId = null)
    {
        Relation = relation;
        City = city;
        Note = note;
        DeathYear = deathYear;
        PhotoImageId = photoImageId;
    }

    /// <summary>Corrects every field at once, the name and the parent included. Used by the bulk import.</summary>
    public void Edit(string fullName, Guid? parentPersonId, int? birthYear, int? deathYear,
        string? relation, string? city, string? note, Guid? photoImageId, Guid? memberId)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new DomainException("person.name_required", "A person needs a name.");
        FullName = fullName.Trim();
        ParentPersonId = parentPersonId;
        BirthYear = birthYear;
        DeathYear = deathYear;
        Relation = relation;
        City = city;
        Note = note;
        PhotoImageId = photoImageId;
        MemberId = memberId;
    }
}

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
