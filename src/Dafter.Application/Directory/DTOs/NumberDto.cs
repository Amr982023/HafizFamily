using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Directory;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Directory;

public sealed record NumberDto(Guid MemberId, string Name, string? Phone, string? Branch, bool OptedIn);
