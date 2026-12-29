using Dafter.Application.Abstractions;
using Dafter.Application.Auth;
using Dafter.Infrastructure.Caching;
using Dafter.Infrastructure.Email;
using Dafter.Infrastructure.Images;
using Dafter.Infrastructure.Persistence;
using Dafter.Infrastructure.Security;
using Dafter.Infrastructure.Videos;
using Dafter.Application.Videos;
using Dafter.Application.Videos.Interfaces;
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
        services.Configure<VideoOptions>(configuration.GetSection(VideoOptions.Section));
        services.AddSingleton<IVideoStore, FileVideoStore>();
        services.AddSingleton<IVideoTicket, HmacVideoTicket>();
        services.AddScoped<IVideoService, VideoService>();
        services.AddScoped<Dafter.Application.Images.Interfaces.IImageService, Dafter.Application.Images.ImageService>();
        services.AddScoped<IEmailSender, LoggingEmailSender>();
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();

        services.AddScoped<IAuthService, AuthService>();

        // Sections
        services.AddScoped<IChatService, Dafter.Application.Chat.ChatService>();
        services.AddScoped<IFeedService, Dafter.Application.Feed.FeedService>();
        services.AddScoped<IEngagementService, Dafter.Application.Engagement.EngagementService>();
        services.AddScoped<IMembersService, Dafter.Application.Members.MembersService>();
        services.AddScoped<IAdminService, Dafter.Application.Admin.AdminService>();

        services.AddScoped<IKitchenService, Dafter.Application.Kitchen.KitchenService>();

        services.AddScoped<ISectionsService, Dafter.Application.Sections.SectionsService>();

        services.AddScoped<IMemoriesService, Dafter.Application.Memories.MemoriesService>();


        services.AddScoped<ITreeService, Dafter.Application.Tree.TreeService>();

        services.AddScoped<ICalendarService, Dafter.Application.Calendar.CalendarService>();

        services.AddScoped<IDirectoryService, Dafter.Application.Directory.DirectoryService>();

        services.AddScoped<IMarketService, Dafter.Application.Market.MarketService>();

        services.AddSingleton<Dafter.Application.Book.IBookExporter, Dafter.Infrastructure.Book.QuestBookExporter>();
        services.AddScoped<IBookService, Dafter.Application.Book.BookService>();

        services.AddScoped<INotificationsService, Dafter.Application.Notifications.NotificationsService>();

        return services;
    }
}
