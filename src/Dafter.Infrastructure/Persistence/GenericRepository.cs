using Dafter.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Persistence;

/// <summary>The generic repository, the only place that touches a DbSet for plain CRUD.</summary>
public class GenericRepository<T>(DbContext db) : IRepository<T> where T : class
{
    public Task<T?> FindAsync(Guid id, CancellationToken ct) => db.Set<T>().FindAsync([id], ct).AsTask();

    public Task<T?> FindByAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken ct) =>
        db.Set<T>().FirstOrDefaultAsync(predicate, ct);

    public Task<bool> AnyAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken ct) =>
        db.Set<T>().AnyAsync(predicate, ct);

    public async Task AddAsync(T entity, CancellationToken ct) => await db.Set<T>().AddAsync(entity, ct);

    public void Update(T entity) => db.Set<T>().Update(entity);

    public void Remove(T entity) => db.Set<T>().Remove(entity);
}
