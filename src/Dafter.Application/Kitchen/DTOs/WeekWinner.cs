using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Kitchen;

namespace Dafter.Application.Kitchen;

public sealed record WeekWinner(string WeekKey, string Name, string OwnerName, Guid ImageId, int Votes, int Dishes);
