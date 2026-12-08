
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
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<DemoOrder> DemoOrders => Set<DemoOrder>();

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

        var cart = builder.Entity<CartItem>();
        cart.HasKey(item => new { item.BuyerId, item.ListingId });
        cart.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.BuyerId);
        cart.HasOne(item => item.Listing).WithMany().HasForeignKey(item => item.ListingId);

        var order = builder.Entity<DemoOrder>();
        order.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.BuyerId);
        order.HasMany(item => item.Items).WithOne().HasForeignKey(item => item.OrderId);

        var orderItem = builder.Entity<DemoOrderItem>();
        orderItem.ToTable("DemoOrderItems");
        orderItem.HasKey(item => new { item.OrderId, item.ListingId });
        orderItem.Property(item => item.Name).HasMaxLength(120);
        orderItem.Property(item => item.Price).HasPrecision(10, 2);
    }
}
