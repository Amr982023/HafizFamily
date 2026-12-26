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

    public Dafter.Domain.Feed.IEngagementRepository Engagement =>
        (Dafter.Domain.Feed.IEngagementRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Feed.IEngagementRepository),
            _ => new Feed.EngagementRepository((AppDbContext)db));

    public Dafter.Domain.Auth.IAuthRepository Auth =>
        (Dafter.Domain.Auth.IAuthRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Auth.IAuthRepository),
            _ => new Auth.AuthRepository((AppDbContext)db));

    public Dafter.Domain.Feed.IFeedRepository Posts =>
        (Dafter.Domain.Feed.IFeedRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Feed.IFeedRepository),
            _ => new Feed.FeedRepository((AppDbContext)db));

    public Dafter.Domain.Chat.IChatRepository Chat =>
        (Dafter.Domain.Chat.IChatRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Chat.IChatRepository),
            _ => new Chat.ChatRepository((AppDbContext)db));

    public Dafter.Domain.Notifications.INotificationRepository Notifications =>
        (Dafter.Domain.Notifications.INotificationRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Notifications.INotificationRepository),
            _ => new Notifications.NotificationRepository((AppDbContext)db));

    public Dafter.Domain.Calendar.ICalendarRepository Calendar =>
        (Dafter.Domain.Calendar.ICalendarRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Calendar.ICalendarRepository),
            _ => new Calendar.CalendarRepository((AppDbContext)db));

    public Dafter.Domain.Kitchen.IKitchenRepository Kitchen =>
        (Dafter.Domain.Kitchen.IKitchenRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Kitchen.IKitchenRepository),
            _ => new Kitchen.KitchenRepository((AppDbContext)db));

    public Dafter.Domain.Memories.IMemoryRepository Memories =>
        (Dafter.Domain.Memories.IMemoryRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Memories.IMemoryRepository),
            _ => new Memories.MemoryRepository((AppDbContext)db));

    public Dafter.Domain.Directory.IDirectoryRepository Directory =>
        (Dafter.Domain.Directory.IDirectoryRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Directory.IDirectoryRepository),
            _ => new Directory.DirectoryRepository((AppDbContext)db));

    public Dafter.Domain.Tree.ITreeRepository Tree =>
        (Dafter.Domain.Tree.ITreeRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Tree.ITreeRepository),
            _ => new Tree.TreeRepository((AppDbContext)db));

    public Dafter.Domain.Book.IBookRepository Book =>
        (Dafter.Domain.Book.IBookRepository)_repositories.GetOrAdd(typeof(Dafter.Domain.Book.IBookRepository),
            _ => new Book.BookRepository((AppDbContext)db));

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
