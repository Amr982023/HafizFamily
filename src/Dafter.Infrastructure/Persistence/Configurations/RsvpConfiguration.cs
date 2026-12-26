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

public sealed class RsvpConfiguration : IEntityTypeConfiguration<Rsvp>
{
    public void Configure(EntityTypeBuilder<Rsvp> e)
    {
        e.ToTable("rsvps");
        e.HasKey(x => x.Id);
        e.Property(x => x.Answer).HasConversion<string>().HasMaxLength(16);
        e.HasIndex(x => new { x.EventId, x.MemberId }).IsUnique();
    
    }
}
