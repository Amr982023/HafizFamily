using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Infrastructure.Caching;
using Dafter.Infrastructure.Email;
using Dafter.Infrastructure.Images;
using Dafter.Infrastructure.Persistence;
using Dafter.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Dafter.Application.Admin.Interfaces;

using Dafter.Application.Auth.Interfaces;

using Dafter.Application.Book.Interfaces;

using Dafter.Application.Calendar.Interfaces;

using Dafter.Application.Chat.Interfaces;

using Dafter.Application.Directory.Interfaces;

using Dafter.Application.Engagement.Interfaces;

using Dafter.Application.Feed.Interfaces;

using Dafter.Application.Kitchen.Interfaces;

using Dafter.Application.Market.Interfaces;

using Dafter.Application.Members.Interfaces;

using Dafter.Application.Memories.Interfaces;

using Dafter.Application.Notifications.Interfaces;

using Dafter.Application.Sections.Interfaces;

using Dafter.Application.Tree.Interfaces;

namespace Dafter.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var relational = configuration.GetConnectionString("Relational")
            ?? throw new InvalidOperationException("ConnectionStrings:Relational is not configured.");
        var images = configuration.GetConnectionString("Images")
            ?? throw new InvalidOperationException("ConnectionStrings:Images is not configured.");

        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(relational, npg => npg.EnableRetryOnFailure(3)));
        services.AddDbContext<ImagesDbContext>(o => o.UseNpgsql(images, npg => npg.EnableRetryOnFailure(3)));

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<Dafter.Domain.Common.IUnitOfWork>(sp => new UnitOfWork(sp.GetRequiredService<AppDbContext>()));

        // One process-wide cache by default; point Caching:Redis at a free Redis instance to share it.
        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
            services.AddStackExchangeRedisCache(o => o.Configuration = redis);
        else
            services.AddDistributedMemoryCache();

        services.AddSingleton<ICacheService, ResilientCacheService>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IOtpService, OtpService>();
        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();
        services.AddScoped<IImageStore, DatabaseImageStore>();
        services.AddScoped<IEmailSender, LoggingEmailSender>();
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();

        services.AddScoped<IRegisterHandler, RegisterHandler>();
        services.AddScoped<IVerifyEmailHandler, VerifyEmailHandler>();
        services.AddScoped<ILoginHandler, LoginHandler>();
        services.AddScoped<IGoogleSignInHandler, GoogleSignInHandler>();
        services.AddScoped<IRefreshHandler, RefreshHandler>();
        services.AddScoped<IForgotPasswordHandler, ForgotPasswordHandler>();
        services.AddScoped<IResetPasswordHandler, ResetPasswordHandler>();
        services.AddScoped<IActivateMemberHandler, ActivateMemberHandler>();
        services.AddScoped<IMemberProfileReader, MemberProfileReader>();

        // Sections
        services.AddScoped<IFeedReader, Dafter.Application.Feed.FeedReader>();
        services.AddScoped<ICreatePostHandler, Dafter.Application.Feed.CreatePostHandler>();
        services.AddScoped<IEngagementHandler, Dafter.Application.Engagement.EngagementHandler>();
        services.AddScoped<IMemberChoices, Dafter.Application.Engagement.MemberChoices>();
        services.AddScoped<ISetBirthdayHandler, Dafter.Application.Members.SetBirthdayHandler>();
        services.AddScoped<IAdminMembersReader, Dafter.Application.Admin.AdminMembersReader>();
        services.AddScoped<IRemoveMemberHandler, Dafter.Application.Admin.RemoveMemberHandler>();
        services.AddScoped<IDeactivateMemberHandler, Dafter.Application.Admin.DeactivateMemberHandler>();
        services.AddScoped<IReactHandler, Dafter.Application.Feed.ReactHandler>();
        services.AddScoped<IDeletePostHandler, Dafter.Application.Feed.DeletePostHandler>();

        services.AddScoped<IKitchenReader, Dafter.Application.Kitchen.KitchenReader>();
        services.AddScoped<IKitchenArchive, Dafter.Application.Kitchen.KitchenArchive>();
        services.AddScoped<IAddDishHandler, Dafter.Application.Kitchen.AddDishHandler>();
        services.AddScoped<IVoteDishHandler, Dafter.Application.Kitchen.VoteDishHandler>();

        services.AddScoped<ISectionYearsReader, Dafter.Application.Sections.SectionYearsReader>();

        services.AddScoped<IMemoryReader, Dafter.Application.Memories.MemoryReader>();
        services.AddScoped<ICreateMemoryHandler, Dafter.Application.Memories.CreateMemoryHandler>();
        services.AddScoped<IEditMemoryHandler, Dafter.Application.Memories.EditMemoryHandler>();
        services.AddScoped<IGuessGameHandler, Dafter.Application.Memories.GuessGameHandler>();
        services.AddScoped<IAddVoiceStoryHandler, Dafter.Application.Memories.AddVoiceStoryHandler>();

        services.AddScoped<IChatReader, Dafter.Application.Chat.ChatReader>();
        services.AddScoped<ISendMessageHandler, Dafter.Application.Chat.SendMessageHandler>();
        services.AddScoped<IReactToMessageHandler, Dafter.Application.Chat.ReactToMessageHandler>();
        services.AddScoped<IDeleteMessageHandler, Dafter.Application.Chat.DeleteMessageHandler>();

        services.AddScoped<ITreeReader, Dafter.Application.Tree.TreeReader>();
        services.AddScoped<ITreeWriteHandler, Dafter.Application.Tree.TreeWriteHandler>();
        services.AddScoped<ITreeImportHandler, Dafter.Application.Tree.TreeImportHandler>();

        services.AddScoped<ICalendarReader, Dafter.Application.Calendar.CalendarReader>();
        services.AddScoped<IEventWriteHandler, Dafter.Application.Calendar.EventWriteHandler>();

        services.AddScoped<IDirectoryReader, Dafter.Application.Directory.DirectoryReader>();
        services.AddScoped<ITrustWriteHandler, Dafter.Application.Directory.TrustWriteHandler>();

        services.AddScoped<IMarketReader, Dafter.Application.Market.MarketReader>();
        services.AddScoped<IMarketWriteHandler, Dafter.Application.Market.MarketWriteHandler>();

        services.AddSingleton<Dafter.Application.Book.IBookExporter, Dafter.Infrastructure.Book.QuestBookExporter>();
        services.AddScoped<IBookAssembler, Dafter.Application.Book.BookAssembler>();

        services.AddScoped<INotificationReader, Dafter.Application.Notifications.NotificationReader>();
        services.AddScoped<IMarkNotificationsSeenHandler, Dafter.Application.Notifications.MarkNotificationsSeenHandler>();

        return services;
    }
}
