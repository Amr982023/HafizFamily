using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Application.Common;

/// <summary>The relational store. Image bytes live in a separate database and never appear here.</summary>
public interface IAppDbContext
{
    DbSet<Member> Members { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<OtpCode> OtpCodes { get; }

    DbSet<Dafter.Domain.Feed.Post> Posts { get; }
    DbSet<Dafter.Domain.Feed.PostImage> PostImages { get; }
    DbSet<Dafter.Domain.Feed.Comment> Comments { get; }
    DbSet<Dafter.Domain.Feed.Reaction> Reactions { get; }

    DbSet<Dafter.Domain.Kitchen.Dish> Dishes { get; }
    DbSet<Dafter.Domain.Kitchen.DishVote> DishVotes { get; }

    DbSet<Dafter.Domain.Memories.Memory> Memories { get; }
    DbSet<Dafter.Domain.Memories.MemoryImage> MemoryImages { get; }
    DbSet<Dafter.Domain.Memories.GuessGame> GuessGames { get; }
    DbSet<Dafter.Domain.Memories.Guess> Guesses { get; }
    DbSet<Dafter.Domain.Memories.VoiceStory> VoiceStories { get; }

    DbSet<Dafter.Domain.Chat.Message> Messages { get; }
    DbSet<Dafter.Domain.Chat.MessageReaction> MessageReactions { get; }
    DbSet<Dafter.Domain.Chat.ModerationLog> ModerationLog { get; }

    DbSet<Dafter.Domain.Tree.Person> People { get; }
    DbSet<Dafter.Domain.Tree.TreeSuggestion> TreeSuggestions { get; }

    DbSet<Dafter.Domain.Calendar.Event> Events { get; }
    DbSet<Dafter.Domain.Calendar.Rsvp> Rsvps { get; }

    DbSet<Dafter.Domain.Directory.TrustEntry> TrustEntries { get; }
    DbSet<Dafter.Domain.Market.MarketItem> MarketItems { get; }

    DbSet<Dafter.Domain.Notifications.Notification> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
