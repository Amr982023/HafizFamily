using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Memories;

public sealed record GuessGameDto(Guid Id, Guid ImageId, string? Hint, int GuessCount, string? Answer, bool Revealed, bool Mine);
