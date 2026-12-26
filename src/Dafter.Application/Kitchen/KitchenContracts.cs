using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Kitchen;

public sealed record DishDto(Guid Id, string Name, string? Note, Guid OwnerId, string OwnerName, Guid ImageId,
    int Votes, bool VotedByMe, DateTimeOffset CreatedAt, int Likes, bool LikedByMe, int Comments);

public sealed record WeekWinner(string WeekKey, string Name, string OwnerName, Guid ImageId, int Votes, int Dishes);
