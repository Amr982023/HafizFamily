using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree;

public sealed record PersonPageDto(PersonDto Person, IReadOnlyList<PersonDto> Children,
    IReadOnlyList<PersonDto> Siblings, int PhotoCount, int MemoryCount);
