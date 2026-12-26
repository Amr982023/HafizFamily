using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;

namespace Dafter.Application.Memories.Interfaces;

public interface IAddVoiceStoryHandler
{
    Task<Result<Guid>> HandleAsync(Guid speakerId, string weekKey, string title, Guid audioId, int durationSeconds, CancellationToken ct);
}
