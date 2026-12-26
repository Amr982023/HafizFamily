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

public sealed class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> e)
    {
        e.ToTable("people");
        e.HasKey(x => x.Id);
        e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        e.Property(x => x.Relation).HasMaxLength(80);
        e.Property(x => x.SpouseName).HasMaxLength(200);
        e.Property(x => x.Gender).HasConversion<string>().HasMaxLength(8);
        e.Property(x => x.City).HasMaxLength(120);
        e.Property(x => x.Note).HasMaxLength(1000);
        e.HasIndex(x => x.ParentPersonId);
        e.HasIndex(x => x.MemberId);
    
    }
}
