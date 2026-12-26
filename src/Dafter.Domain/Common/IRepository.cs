namespace Dafter.Domain.Common;

/// <summary>
/// The generic repository every aggregate gets. Queries stay inside the implementation, in
/// Infrastructure, so nothing above this line knows how rows are fetched.
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> FindAsync(Guid id, CancellationToken ct);

    Task<T?> FindByAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken ct);

    Task<bool> AnyAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate, CancellationToken ct);

    Task AddAsync(T entity, CancellationToken ct);

    void Update(T entity);

    void Remove(T entity);
}
