using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Feed;

public sealed record CreatePostRequest(string Body, IReadOnlyList<Guid>? ImageIds);
