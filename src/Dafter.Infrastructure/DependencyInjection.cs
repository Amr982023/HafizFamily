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

        services.AddScoped<RegisterHandler>();
        services.AddScoped<VerifyEmailHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<GoogleSignInHandler>();
        services.AddScoped<RefreshHandler>();
        services.AddScoped<ForgotPasswordHandler>();
        services.AddScoped<ResetPasswordHandler>();
        services.AddScoped<ActivateMemberHandler>();
        services.AddScoped<MemberProfileReader>();

        // Sections
        services.AddScoped<Dafter.Application.Feed.FeedReader>();
        services.AddScoped<Dafter.Application.Feed.CreatePostHandler>();
        services.AddScoped<Dafter.Application.Engagement.EngagementHandler>();
        services.AddScoped<Dafter.Application.Engagement.MemberChoices>();
        services.AddScoped<Dafter.Application.Members.SetBirthdayHandler>();
        services.AddScoped<Dafter.Application.Admin.AdminMembersReader>();
        services.AddScoped<Dafter.Application.Admin.RemoveMemberHandler>();
        services.AddScoped<Dafter.Application.Admin.DeactivateMemberHandler>();
        services.AddScoped<Dafter.Application.Feed.ReactHandler>();
        services.AddScoped<Dafter.Application.Feed.DeletePostHandler>();

        services.AddScoped<Dafter.Application.Kitchen.KitchenReader>();
        services.AddScoped<Dafter.Application.Kitchen.KitchenArchive>();
        services.AddScoped<Dafter.Application.Kitchen.AddDishHandler>();
        services.AddScoped<Dafter.Application.Kitchen.VoteDishHandler>();

        services.AddScoped<Dafter.Application.Sections.SectionYearsReader>();

        services.AddScoped<Dafter.Application.Memories.MemoryReader>();
        services.AddScoped<Dafter.Application.Memories.CreateMemoryHandler>();
        services.AddScoped<Dafter.Application.Memories.EditMemoryHandler>();
        services.AddScoped<Dafter.Application.Memories.GuessGameHandler>();
        services.AddScoped<Dafter.Application.Memories.AddVoiceStoryHandler>();

        services.AddScoped<Dafter.Application.Chat.ChatReader>();
        services.AddScoped<Dafter.Application.Chat.SendMessageHandler>();
        services.AddScoped<Dafter.Application.Chat.ReactToMessageHandler>();
        services.AddScoped<Dafter.Application.Chat.DeleteMessageHandler>();

        services.AddScoped<Dafter.Application.Tree.TreeReader>();
        services.AddScoped<Dafter.Application.Tree.TreeWriteHandler>();
        services.AddScoped<Dafter.Application.Tree.TreeImportHandler>();

        services.AddScoped<Dafter.Application.Calendar.CalendarReader>();
        services.AddScoped<Dafter.Application.Calendar.EventWriteHandler>();

        services.AddScoped<Dafter.Application.Directory.DirectoryReader>();
        services.AddScoped<Dafter.Application.Directory.TrustWriteHandler>();

        services.AddScoped<Dafter.Application.Market.MarketReader>();
        services.AddScoped<Dafter.Application.Market.MarketWriteHandler>();

        services.AddSingleton<Dafter.Application.Book.IBookExporter, Dafter.Infrastructure.Book.QuestBookExporter>();
        services.AddScoped<Dafter.Application.Book.BookAssembler>();

        services.AddScoped<Dafter.Application.Notifications.NotificationReader>();
        services.AddScoped<Dafter.Application.Notifications.MarkNotificationsSeenHandler>();

        return services;
    }
}
