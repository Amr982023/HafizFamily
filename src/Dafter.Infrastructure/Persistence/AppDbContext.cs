using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Dafter.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Persistence;

/// <summary>Relational store (Neon project 1). Holds no image bytes.</summary>
public sealed partial class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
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
    public DbSet<Domain.Memories.MemoryVideo> MemoryVideos => Set<Domain.Memories.MemoryVideo>();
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
        // Applied one by one in the order the model grew, not by assembly scan:
        // ImagesDbContext shares this assembly and must not pick up the relational model.
        modelBuilder.ApplyConfiguration(new MemberConfiguration());
        modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
        modelBuilder.ApplyConfiguration(new OtpCodeConfiguration());
        modelBuilder.ApplyConfiguration(new PostConfiguration());
        modelBuilder.ApplyConfiguration(new PostImageConfiguration());
        modelBuilder.ApplyConfiguration(new CommentConfiguration());
        modelBuilder.ApplyConfiguration(new ReactionConfiguration());
        modelBuilder.ApplyConfiguration(new DishConfiguration());
        modelBuilder.ApplyConfiguration(new DishVoteConfiguration());
        modelBuilder.ApplyConfiguration(new MemoryConfiguration());
        modelBuilder.ApplyConfiguration(new MemoryImageConfiguration());
        modelBuilder.ApplyConfiguration(new MemoryVideoConfiguration());
        modelBuilder.ApplyConfiguration(new GuessGameConfiguration());
        modelBuilder.ApplyConfiguration(new GuessConfiguration());
        modelBuilder.ApplyConfiguration(new VoiceStoryConfiguration());
        modelBuilder.ApplyConfiguration(new MessageConfiguration());
        modelBuilder.ApplyConfiguration(new MessageReactionConfiguration());
        modelBuilder.ApplyConfiguration(new ModerationLogConfiguration());
        modelBuilder.ApplyConfiguration(new PersonConfiguration());
        modelBuilder.ApplyConfiguration(new TreeSuggestionConfiguration());
        modelBuilder.ApplyConfiguration(new EventConfiguration());
        modelBuilder.ApplyConfiguration(new RsvpConfiguration());
        modelBuilder.ApplyConfiguration(new TrustEntryConfiguration());
        modelBuilder.ApplyConfiguration(new NotificationConfiguration());
        modelBuilder.ApplyConfiguration(new MarketItemConfiguration());
    }
}
