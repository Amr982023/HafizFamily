namespace Dafter.Domain.Common;

/// <summary>
/// The only door an application service has to persistence: repositories come from here, and
/// nothing is written until <see cref="SaveChangesAsync"/> is called.
/// </summary>
public interface IUnitOfWork
{
    IRepository<T> Repository<T>() where T : class;

    Members.IMemberRepository Members { get; }

    Feed.IFeedRepository Posts { get; }

    ISectionYearsRepository SectionYears { get; }

    Task<int> SaveChangesAsync(CancellationToken ct);
}
