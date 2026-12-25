using Dafter.Application.Common;
using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Persistence;

/// <summary>Relational store (Neon project 1). Holds no image bytes.</summary>
public sealed partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();

    public DbSet<Domain.Feed.Post> Posts => Set<Domain.Feed.Post>();
    public DbSet<Domain.Feed.PostImage> PostImages => Set<Domain.Feed.PostImage>();
    public DbSet<Domain.Feed.Comment> Comments => Set<Domain.Feed.Comment>();
    public DbSet<Domain.Feed.Reaction> Reactions => Set<Domain.Feed.Reaction>();

    public DbSet<Domain.Kitchen.Dish> Dishes => Set<Domain.Kitchen.Dish>();
    public DbSet<Domain.Kitchen.DishVote> DishVotes => Set<Domain.Kitchen.DishVote>();

    public DbSet<Domain.Memories.Memory> Memories => Set<Domain.Memories.Memory>();
    public DbSet<Domain.Memories.MemoryImage> MemoryImages => Set<Domain.Memories.MemoryImage>();
    public DbSet<Domain.Memories.GuessGame> GuessGames => Set<Domain.Memories.GuessGame>();
    public DbSet<Domain.Memories.Guess> Guesses => Set<Domain.Memories.Guess>();
    public DbSet<Domain.Memories.VoiceStory> VoiceStories => Set<Domain.Memories.VoiceStory>();

    public DbSet<Domain.Chat.Message> Messages => Set<Domain.Chat.Message>();
    public DbSet<Domain.Chat.MessageReaction> MessageReactions => Set<Domain.Chat.MessageReaction>();
    public DbSet<Domain.Chat.ModerationLog> ModerationLog => Set<Domain.Chat.ModerationLog>();

    public DbSet<Domain.Tree.Person> People => Set<Domain.Tree.Person>();
    public DbSet<Domain.Tree.TreeSuggestion> TreeSuggestions => Set<Domain.Tree.TreeSuggestion>();

    public DbSet<Domain.Calendar.Event> Events => Set<Domain.Calendar.Event>();
    public DbSet<Domain.Calendar.Rsvp> Rsvps => Set<Domain.Calendar.Rsvp>();

    public DbSet<Domain.Directory.TrustEntry> TrustEntries => Set<Domain.Directory.TrustEntry>();
    public DbSet<Domain.Market.MarketItem> MarketItems => Set<Domain.Market.MarketItem>();
    public DbSet<Domain.Notifications.Notification> Notifications => Set<Domain.Notifications.Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Member>(e =>
        {
            e.ToTable("members");
            e.HasKey(x => x.Id);
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Email).HasMaxLength(254).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.PasswordHash).HasMaxLength(400).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(32);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.MemberId);
            e.HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OtpCode>(e =>
        {
            e.ToTable("otp_codes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).HasMaxLength(254).IsRequired();
            e.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.CodeHash).HasMaxLength(128).IsRequired();
            e.Property(x => x.BindingId).HasMaxLength(64).IsRequired();
            e.Property(x => x.RequestedFromIp).HasMaxLength(64);
            e.HasIndex(x => new { x.Email, x.Purpose, x.CreatedAt });
        });

        ConfigureSections(modelBuilder);
    }
}
