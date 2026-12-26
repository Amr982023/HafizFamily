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

public sealed class TrustEntryConfiguration : IEntityTypeConfiguration<TrustEntry>
{
    public void Configure(EntityTypeBuilder<TrustEntry> e)
    {
        e.ToTable("trust_entries");
        e.HasKey(x => x.Id);
        e.Property(x => x.Name).HasMaxLength(200).IsRequired();
        e.Property(x => x.Area).HasMaxLength(120);
        e.Property(x => x.Phone).HasMaxLength(32);
        e.Property(x => x.Note).HasMaxLength(1000);
        e.Property(x => x.Category).HasConversion<string>().HasMaxLength(24);
        e.HasIndex(x => x.Category);
    
    }
}
