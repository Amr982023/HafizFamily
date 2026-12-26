using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree;

public sealed record PersonDto(Guid Id, string FullName, Guid? MemberId, Guid? ParentPersonId,
    int? BirthYear, int? DeathYear, string? Relation, string? City, string? Note, Guid? PhotoImageId,
    string? SpouseName, PersonGender? Gender);

public sealed record PersonPageDto(PersonDto Person, IReadOnlyList<PersonDto> Children,
    IReadOnlyList<PersonDto> Siblings, int PhotoCount, int MemoryCount);

/// <summary>One line of a dictated family: a name, who it hangs under, and the rest when it is known.
/// <c>key</c> is only a handle inside the file, so children can point at their parent.</summary>
public sealed record TreeImportPerson(
    string? Key = null,
    Guid? Id = null,
    string FullName = "",
    string? ParentKey = null,
    Guid? ParentId = null,
    string? Relation = null,
    string? SpouseName = null,
    string? Gender = null,
    int? BirthYear = null,
    int? DeathYear = null,
    string? City = null,
    string? Note = null,
    Guid? PhotoImageId = null,
    Guid? MemberId = null);

public sealed record TreeImportRequest(IReadOnlyList<TreeImportPerson>? People = null, bool DryRun = false);

public sealed record TreeImportProblem(string Path, string Code, string Message);

public sealed record TreeImportRow(string? Key, Guid Id, string FullName, string Action);

public sealed record TreeImportResult(bool DryRun, int Created, int Updated, int Unchanged, IReadOnlyList<TreeImportRow> People);

/// <summary>Either a finished import or the list of lines that stop it. Nothing is written while any line is wrong.</summary>
public sealed record TreeImportOutcome(TreeImportResult? Result, IReadOnlyList<TreeImportProblem> Problems)
{
    public static TreeImportOutcome Ok(TreeImportResult result) => new(result, []);
    public static TreeImportOutcome Invalid(List<TreeImportProblem> problems) => new(null, problems);
}
