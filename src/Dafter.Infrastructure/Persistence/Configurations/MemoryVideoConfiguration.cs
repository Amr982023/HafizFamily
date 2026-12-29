using Dafter.Domain.Memories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dafter.Infrastructure.Persistence.Configurations;

public sealed class MemoryVideoConfiguration : IEntityTypeConfiguration<MemoryVideo>
{
    public void Configure(EntityTypeBuilder<MemoryVideo> e)
    {
        e.ToTable("memory_videos");
        e.HasKey(x => x.Id);
        e.HasIndex(x => x.MemoryId);
    }
}
