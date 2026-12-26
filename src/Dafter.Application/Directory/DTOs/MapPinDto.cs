using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain.Directory;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Directory;

public sealed record MapPinDto(Guid MemberId, string Name, string City, string? Branch);
