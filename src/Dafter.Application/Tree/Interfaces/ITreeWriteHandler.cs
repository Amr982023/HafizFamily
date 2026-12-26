using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree.Interfaces;

public interface ITreeWriteHandler
{
    Task<Result<Guid>> AddAsync(string fullName, Guid? parentPersonId, Guid? memberId, int? birthYear,
        string? relation, string? city, string? spouseName, PersonGender? gender, CancellationToken ct);
    Task<Result<bool>> UpdateAsync(Guid id, PersonEdit edit, CancellationToken ct);
    Task<Result<Guid>> SuggestAsync(Guid memberId, Guid? personId, object payload, CancellationToken ct);
    Task<IReadOnlyList<object>> PendingAsync(CancellationToken ct);
    Task<Result<bool>> ReviewAsync(Guid actorId, Guid suggestionId, bool accept, CancellationToken ct);
}
