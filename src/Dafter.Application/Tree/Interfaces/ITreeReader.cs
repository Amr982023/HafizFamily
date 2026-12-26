using System.Linq.Expressions;
using System.Text.Json;
using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Tree.Interfaces;

public interface ITreeReader
{
    Task<IReadOnlyList<PersonDto>> AllAsync(CancellationToken ct);
    Task<PersonPageDto?> PersonAsync(Guid id, CancellationToken ct);
}
