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

public sealed class MemoryImageConfiguration : IEntityTypeConfiguration<MemoryImage>
{
    public void Configure(EntityTypeBuilder<MemoryImage> e)
    {
        e.ToTable("memory_images");
        e.HasKey(x => x.Id);
        e.HasIndex(x => x.MemoryId);
    
    }
}
