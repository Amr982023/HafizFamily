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

public sealed class TreeSuggestionConfiguration : IEntityTypeConfiguration<TreeSuggestion>
{
    public void Configure(EntityTypeBuilder<TreeSuggestion> e)
    {
        e.ToTable("tree_suggestions");
        e.HasKey(x => x.Id);
        e.Property(x => x.Payload).HasMaxLength(4000).IsRequired();
        e.HasIndex(x => x.ReviewedAt);
    
    }
}
