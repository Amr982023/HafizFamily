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

public sealed class GuessGameConfiguration : IEntityTypeConfiguration<GuessGame>
{
    public void Configure(EntityTypeBuilder<GuessGame> e)
    {
        e.ToTable("guess_games");
        e.HasKey(x => x.Id);
        e.Property(x => x.Hint).HasMaxLength(300);
        e.Property(x => x.Answer).HasMaxLength(200);
        e.HasIndex(x => x.OpenedAt);
    
    }
}
