using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Chat;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Chat;

public sealed record MessageDto(Guid Id, Guid AuthorId, string AuthorName, string Body, DateTimeOffset CreatedAt,
    Guid? ReplyToId, string? ReplyPreview, IReadOnlyList<string> Reactions, bool Deleted, bool DeletedByAdmin,
    bool CanDelete, DateTimeOffset? DeleteDeadline);
