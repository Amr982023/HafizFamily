using System.Collections.Concurrent;
using Dafter.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Persistence;

public sealed class UnitOfWork(DbContext db) : IUnitOfWork
{
    private readonly ConcurrentDictionary<Type, object> _repositories = new();

    public IRepository<T> Repository<T>() where T : class =>
        (IRepository<T>)_repositories.GetOrAdd(typeof(T), _ => new GenericRepository<T>(db));

    public Task<int> SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
