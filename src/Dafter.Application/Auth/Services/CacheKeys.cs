using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Auth;

public static class CacheKeys
{
    public static string MemberProfile(Guid id) => $"member:profile:{id:N}";
}
