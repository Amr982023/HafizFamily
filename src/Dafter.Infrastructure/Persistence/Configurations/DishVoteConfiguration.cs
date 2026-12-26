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

public sealed class DishVoteConfiguration : IEntityTypeConfiguration<DishVote>
{
    public void Configure(EntityTypeBuilder<DishVote> e)
    {
        e.ToTable("dish_votes");
        e.HasKey(x => x.Id);
        e.HasIndex(x => new { x.DishId, x.MemberId }).IsUnique();
    
    }
}
