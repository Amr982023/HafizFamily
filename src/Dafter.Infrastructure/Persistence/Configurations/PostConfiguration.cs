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

public sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> e)
    {
        e.ToTable("posts");
        e.HasKey(x => x.Id);
        e.Property(x => x.Body).HasMaxLength(4000).IsRequired();
        e.HasIndex(x => x.CreatedAt);
        e.HasOne<Domain.Members.Member>().WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Cascade);
    
    }
}
