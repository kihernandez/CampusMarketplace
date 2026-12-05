
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusMarketplace.Web.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingImage> ListingImages => Set<ListingImage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        var listing = builder.Entity<Listing>();
        listing.Property(item => item.Name).HasMaxLength(120);
        listing.Property(item => item.Description).HasMaxLength(2000);
        listing.Property(item => item.Price).HasPrecision(10, 2);
        listing.Property(item => item.Version).IsConcurrencyToken();
        listing.HasIndex(item => new { item.OwnerId, item.Availability });
        listing.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.OwnerId);

        var image = builder.Entity<ListingImage>();
        image.HasIndex(item => new { item.ListingId, item.Position }).IsUnique();
        image.Property(item => item.ContentType).HasMaxLength(32);
        listing.HasMany(item => item.Images).WithOne().HasForeignKey(item => item.ListingId);
    }
}
