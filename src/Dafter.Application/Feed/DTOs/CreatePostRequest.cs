using Dafter.Application.Common;
using Dafter.Domain.Feed;

namespace Dafter.Application.Feed;

public sealed record CreatePostRequest(string Body, IReadOnlyList<Guid>? ImageIds);
