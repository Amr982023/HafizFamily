using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Common;

/// <summary>The relational store. Image bytes live in a separate database and never appear here.</summary>
public interface IAppDbContext
{
    DbSet<Member> Members { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<OtpCode> OtpCodes { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
