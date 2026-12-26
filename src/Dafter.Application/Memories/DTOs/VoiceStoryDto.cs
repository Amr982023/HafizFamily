using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Memories;

public sealed record VoiceStoryDto(Guid Id, string WeekKey, string Title, string SpeakerName, Guid AudioId, int DurationSeconds);
