using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree;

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
