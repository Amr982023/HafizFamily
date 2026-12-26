namespace Dafter.Domain.Common;

/// <summary>
/// The only door an application service has to persistence: repositories come from here, and
/// nothing is written until <see cref="SaveChangesAsync"/> is called.
/// </summary>
public interface IUnitOfWork
{
    IRepository<T> Repository<T>() where T : class;

    Members.IMemberRepository Members { get; }

    Auth.IAuthRepository Auth { get; }

    Feed.IFeedRepository Posts { get; }

    Feed.IEngagementRepository Engagement { get; }

    Chat.IChatRepository Chat { get; }

    Notifications.INotificationRepository Notifications { get; }

    Calendar.ICalendarRepository Calendar { get; }

    Directory.IDirectoryRepository Directory { get; }

    Tree.ITreeRepository Tree { get; }

    Book.IBookRepository Book { get; }

    Kitchen.IKitchenRepository Kitchen { get; }

    Memories.IMemoryRepository Memories { get; }

    ISectionYearsRepository SectionYears { get; }

    Market.IMarketRepository Market { get; }

    Task<int> SaveChangesAsync(CancellationToken ct);
}
