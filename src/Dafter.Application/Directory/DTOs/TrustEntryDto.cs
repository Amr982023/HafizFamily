using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Directory;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Directory;

public sealed record TrustEntryDto(Guid Id, string Category, string Name, string? Area, string? Phone,
    string? Note, string UsedByName, DateTimeOffset CreatedAt);
