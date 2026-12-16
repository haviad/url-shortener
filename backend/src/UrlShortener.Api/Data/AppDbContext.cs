using UrlShortener.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace UrlShortener.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ShortLink> Links => Set<ShortLink>();
    public DbSet<Click> Clicks => Set<Click>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ShortLink>(e =>
        {
            e.ToTable("links");
            e.HasKey(l => l.Id);
            e.Property(l => l.Code).HasMaxLength(ShortLink.CodeMaxLength).IsRequired();
            e.Property(l => l.Url).HasMaxLength(ShortLink.UrlMaxLength).IsRequired();
            e.HasMany(l => l.Clicks).WithOne().HasForeignKey(c => c.LinkId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(l => l.Code).IsUnique();
        });

        modelBuilder.Entity<Click>(e =>
        {
            e.ToTable("clicks");
            e.HasKey(c => c.Id);
            e.Property(c => c.Referrer).HasMaxLength(Click.ReferrerMaxLength);
            e.HasIndex(c => new { c.LinkId, c.At });
        });
    }
}

/// <summary>Lets `dotnet ef` build the model without a running database.</summary>
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time")
            .Options);
}
