using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Memories;

namespace Dafter.Application.Memories;

public sealed record MemoryDto(Guid Id, int Year, int? Month, int? Day, string Title, string Body, string CreatedByName,
    IReadOnlyList<Guid> ImageIds, IReadOnlyList<Guid> VideoIds, DateTimeOffset CreatedAt, int Likes, bool LikedByMe,
    int Comments, bool Mine, Guid? CoverImageId);
