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
