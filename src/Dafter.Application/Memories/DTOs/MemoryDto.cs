using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Memories;

public sealed record MemoryDto(Guid Id, int Year, int? Month, int? Day, string Title, string Body, string CreatedByName,
    IReadOnlyList<Guid> ImageIds, DateTimeOffset CreatedAt, int Likes, bool LikedByMe, int Comments, bool Mine,
    Guid? CoverImageId);
