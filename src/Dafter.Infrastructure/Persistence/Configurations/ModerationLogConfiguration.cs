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

public sealed class ModerationLogConfiguration : IEntityTypeConfiguration<ModerationLog>
{
    public void Configure(EntityTypeBuilder<ModerationLog> e)
    {
        e.ToTable("moderation_log");
        e.HasKey(x => x.Id);
        e.Property(x => x.Action).HasMaxLength(64).IsRequired();
        e.Property(x => x.TargetType).HasMaxLength(32).IsRequired();
        e.Property(x => x.Detail).HasMaxLength(500);
        e.HasIndex(x => x.CreatedAt);
    
    }
}
