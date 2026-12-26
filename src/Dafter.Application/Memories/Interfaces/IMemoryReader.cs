using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Memories.Interfaces;

public interface IMemoryReader
{
    Task<IReadOnlyList<MemoryDto>> ListAsync(Guid viewerId, int? year, int? month, int? day, CancellationToken ct);
    sealed record YearCount(int Year, int Count, int Photos);
    Task<IReadOnlyList<MemoryReader.YearCount>> ArchiveAsync(CancellationToken ct);
    Task<IReadOnlyList<int>> YearsAsync(CancellationToken ct);
    Task<IReadOnlyList<GuessGameDto>> GamesAsync(Guid viewerId, CancellationToken ct);
    Task<IReadOnlyList<VoiceStoryDto>> StoriesAsync(CancellationToken ct);
}
