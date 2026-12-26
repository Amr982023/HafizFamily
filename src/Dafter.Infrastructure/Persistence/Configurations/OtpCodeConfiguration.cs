using Dafter.Domain.Auth;
using Dafter.Domain.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dafter.Infrastructure.Persistence.Configurations;

public sealed class OtpCodeConfiguration : IEntityTypeConfiguration<OtpCode>
{
    public void Configure(EntityTypeBuilder<OtpCode> e)
    {
        e.ToTable("otp_codes");
        e.HasKey(x => x.Id);
        e.Property(x => x.Email).HasMaxLength(254).IsRequired();
        e.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(32);
        e.Property(x => x.CodeHash).HasMaxLength(128).IsRequired();
        e.Property(x => x.BindingId).HasMaxLength(64).IsRequired();
        e.Property(x => x.RequestedFromIp).HasMaxLength(64);
        e.HasIndex(x => new { x.Email, x.Purpose, x.CreatedAt });
    
    }
}
