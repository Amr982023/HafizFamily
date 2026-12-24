using Microsoft.EntityFrameworkCore;

namespace Dafter.Infrastructure.Persistence;

/// <summary>Image store (Neon project 2). Bytes only, no joins back to the relational database.</summary>
public sealed class ImagesDbContext(DbContextOptions<ImagesDbContext> options) : DbContext(options)
{
    public DbSet<ImageAsset> Images => Set<ImageAsset>();
    public DbSet<AudioAsset> Audio => Set<AudioAsset>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ImageAsset>(e =>
        {
            e.ToTable("images");
            e.HasKey(x => x.Id);
            e.Property(x => x.ContentType).HasMaxLength(64).IsRequired();
            e.Property(x => x.Bytes).IsRequired();
            e.Property(x => x.ThumbnailBytes).IsRequired();
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<AudioAsset>(e =>
        {
            e.ToTable("audio");
            e.HasKey(x => x.Id);
            e.Property(x => x.ContentType).HasMaxLength(64).IsRequired();
            e.Property(x => x.Bytes).IsRequired();
            e.HasIndex(x => x.OwnerId);
        });
    }
}

public sealed class AudioAsset
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string ContentType { get; set; } = "audio/mpeg";
    public int DurationSeconds { get; set; }
    public byte[] Bytes { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ImageAsset
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string ContentType { get; set; } = "image/webp";
    public int Width { get; set; }
    public int Height { get; set; }
    public byte[] Bytes { get; set; } = [];
    public byte[] ThumbnailBytes { get; set; } = [];
    public DateTimeOffset CreatedAt { get; set; }
}
