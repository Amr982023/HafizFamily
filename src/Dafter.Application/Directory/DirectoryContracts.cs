using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Directory;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Directory;

public sealed record TrustEntryDto(Guid Id, string Category, string Name, string? Area, string? Phone,
    string? Note, string UsedByName, DateTimeOffset CreatedAt);

public sealed record NumberDto(Guid MemberId, string Name, string? Phone, string? Branch, bool OptedIn);

public sealed record MapPinDto(Guid MemberId, string Name, string City, string? Branch);
