using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Engagement;

public sealed record CommentDto(Guid Id, string AuthorName, Guid AuthorId, string Body, DateTimeOffset CreatedAt);

public sealed record ReactorDto(Guid MemberId, string Name);

public sealed record MemberChoice(Guid Id, string Name, DateOnly? BirthDate);
