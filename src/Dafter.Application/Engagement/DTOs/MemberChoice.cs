using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Feed;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Engagement;

public sealed record MemberChoice(Guid Id, string Name, DateOnly? BirthDate);
