using Dafter.Application.Abstractions;
using Dafter.Application.Common;
using Dafter.Domain;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;

namespace Dafter.Application.Auth;

public static class CacheKeys
{
    public static string MemberProfile(Guid id) => $"member:profile:{id:N}";
}
