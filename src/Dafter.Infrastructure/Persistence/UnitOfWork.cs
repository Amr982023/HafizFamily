using System.Collections.Concurrent;
using Dafter.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Persistence;

public sealed class UnitOfWork(DbContext db) : IUnitOfWork
{
    private readonly ConcurrentDictionary<Type, object> _repositories = new();

    public Dafter.Domain.Members.IMemberRepository Members =>
        (Dafter.Domain.Members.IMemberRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Members.IMemberRepository),
            _ => new Members.MemberRepository((AppDbContext)db));

    public Dafter.Domain.Feed.IFeedRepository Posts =>
        (Dafter.Domain.Feed.IFeedRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Feed.IFeedRepository),
            _ => new Feed.FeedRepository((AppDbContext)db));

    public Dafter.Domain.Common.ISectionYearsRepository SectionYears =>
        (Dafter.Domain.Common.ISectionYearsRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Common.ISectionYearsRepository),
            _ => new SectionYearsRepository((AppDbContext)db));

    public Dafter.Domain.Market.IMarketRepository Market =>
        (Dafter.Domain.Market.IMarketRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Market.IMarketRepository),
            _ => new Market.MarketRepository((AppDbContext)db));

    public IRepository<T> Repository<T>() where T : class =>
        (IRepository<T>)_repositories.GetOrAdd(typeof(T), _ => new GenericRepository<T>(db));

    public Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
