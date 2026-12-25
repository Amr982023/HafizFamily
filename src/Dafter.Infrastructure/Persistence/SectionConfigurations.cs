using Dafter.Domain.Calendar;
using Dafter.Domain.Chat;
using Dafter.Domain.Directory;
using Dafter.Domain.Feed;
using Dafter.Domain.Kitchen;
using Dafter.Domain.Market;
using Dafter.Domain.Memories;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Persistence;

public sealed partial class AppDbContext
{
    private static void ConfigureSections(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Post>(e =>
        {
            e.ToTable("posts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Body).HasMaxLength(4000).IsRequired();
            e.HasIndex(x => x.CreatedAt);
            e.HasOne<Domain.Members.Member>().WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PostImage>(e =>
        {
            e.ToTable("post_images");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.PostId);
        });

        modelBuilder.Entity<Comment>(e =>
        {
            e.ToTable("comments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Target).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.Target, x.TargetId });
        });

        modelBuilder.Entity<Reaction>(e =>
        {
            e.ToTable("reactions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Kind).HasMaxLength(24).IsRequired();
            e.HasIndex(x => new { x.Target, x.TargetId, x.MemberId }).IsUnique();
        });

        modelBuilder.Entity<Dish>(e =>
        {
            e.ToTable("dishes");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.WeekKey).HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.WeekKey);
            e.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<DishVote>(e =>
        {
            e.ToTable("dish_votes");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.DishId, x.MemberId }).IsUnique();
        });

        modelBuilder.Entity<Memory>(e =>
        {
            e.ToTable("memories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Body).HasMaxLength(4000);
            e.HasIndex(x => x.Year);
        });

        modelBuilder.Entity<MemoryImage>(e =>
        {
            e.ToTable("memory_images");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.MemoryId);
        });

        modelBuilder.Entity<GuessGame>(e =>
        {
            e.ToTable("guess_games");
            e.HasKey(x => x.Id);
            e.Property(x => x.Hint).HasMaxLength(300);
            e.Property(x => x.Answer).HasMaxLength(200);
            e.HasIndex(x => x.OpenedAt);
        });

        modelBuilder.Entity<Guess>(e =>
        {
            e.ToTable("guesses");
            e.HasKey(x => x.Id);
            e.Property(x => x.Text).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.GameId, x.MemberId }).IsUnique();
        });

        modelBuilder.Entity<VoiceStory>(e =>
        {
            e.ToTable("voice_stories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.WeekKey).HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.WeekKey).IsUnique();
        });

        modelBuilder.Entity<Message>(e =>
        {
            e.ToTable("messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<MessageReaction>(e =>
        {
            e.ToTable("message_reactions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Emoji).HasMaxLength(16).IsRequired();
            e.HasIndex(x => new { x.MessageId, x.MemberId, x.Emoji }).IsUnique();
        });

        modelBuilder.Entity<ModerationLog>(e =>
        {
            e.ToTable("moderation_log");
            e.HasKey(x => x.Id);
            e.Property(x => x.Action).HasMaxLength(64).IsRequired();
            e.Property(x => x.TargetType).HasMaxLength(32).IsRequired();
            e.Property(x => x.Detail).HasMaxLength(500);
            e.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<Person>(e =>
        {
            e.ToTable("people");
            e.HasKey(x => x.Id);
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Relation).HasMaxLength(80);
            e.Property(x => x.SpouseName).HasMaxLength(200);
            e.Property(x => x.Gender).HasConversion<string>().HasMaxLength(8);
            e.Property(x => x.City).HasMaxLength(120);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => x.ParentPersonId);
            e.HasIndex(x => x.MemberId);
        });

        modelBuilder.Entity<TreeSuggestion>(e =>
        {
            e.ToTable("tree_suggestions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Payload).HasMaxLength(4000).IsRequired();
            e.HasIndex(x => x.ReviewedAt);
        });

        modelBuilder.Entity<Event>(e =>
        {
            e.ToTable("events");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Place).HasMaxLength(200);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(24);
            e.HasIndex(x => x.StartsAt);
        });

        modelBuilder.Entity<Rsvp>(e =>
        {
            e.ToTable("rsvps");
            e.HasKey(x => x.Id);
            e.Property(x => x.Answer).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.EventId, x.MemberId }).IsUnique();
        });

        modelBuilder.Entity<TrustEntry>(e =>
        {
            e.ToTable("trust_entries");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Area).HasMaxLength(120);
            e.Property(x => x.Phone).HasMaxLength(32);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.Property(x => x.Category).HasConversion<string>().HasMaxLength(24);
            e.HasIndex(x => x.Category);
        });

        modelBuilder.Entity<Domain.Notifications.Notification>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Kind).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.Section).HasMaxLength(32).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Body).HasMaxLength(500);
            e.HasIndex(x => new { x.MemberId, x.CreatedAt });
        });

        modelBuilder.Entity<MarketItem>(e =>
        {
            e.ToTable("market_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.Price).HasPrecision(12, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => x.Status);
        });
    }
}
