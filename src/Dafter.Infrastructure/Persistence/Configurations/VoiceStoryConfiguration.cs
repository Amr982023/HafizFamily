using Dafter.Domain.Calendar;
using Dafter.Domain.Chat;
using Dafter.Domain.Directory;
using Dafter.Domain.Feed;
using Dafter.Domain.Kitchen;
using Dafter.Domain.Market;
using Dafter.Domain.Memories;
using Dafter.Domain.Tree;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dafter.Infrastructure.Persistence.Configurations;

public sealed class VoiceStoryConfiguration : IEntityTypeConfiguration<VoiceStory>
{
    public void Configure(EntityTypeBuilder<VoiceStory> e)
    {
        e.ToTable("voice_stories");
        e.HasKey(x => x.Id);
        e.Property(x => x.Title).HasMaxLength(200).IsRequired();
        e.Property(x => x.WeekKey).HasMaxLength(10).IsRequired();
        e.HasIndex(x => x.WeekKey).IsUnique();
    
    }
}
