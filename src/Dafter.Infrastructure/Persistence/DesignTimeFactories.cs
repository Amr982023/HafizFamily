using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Dafter.Infrastructure.Persistence;

/// <summary>Lets `dotnet ef migrations` run without the API project or a live database.</summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=dafter;Username=postgres;Password=postgres")
            .Options);
}

public sealed class ImagesDbContextFactory : IDesignTimeDbContextFactory<ImagesDbContext>
{
    public ImagesDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ImagesDbContext>()
            .UseNpgsql("Host=localhost;Database=dafter_images;Username=postgres;Password=postgres")
            .Options);
}
