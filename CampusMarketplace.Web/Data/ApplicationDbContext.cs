
using CampusMarketplace.Web.Models;
using CampusMarketplace.Web.Listings;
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

    // Existing Products functionality.
    public DbSet<Product> Products { get; set; } = null!;

    // New Listings functionality.
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingImage> ListingImages => Set<ListingImage>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<DemoOrder> DemoOrders => Set<DemoOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure existing Products.
        modelBuilder.Entity<Product>().HasData(
            new Product
            {
                Id = 1,
                Name = "Programming Textbook",
                Description = "Programming and software development study book.",
                Price = 25.00m,
                Category = "Textbooks",
                ImageUrl = "https://images.unsplash.com/photo-1544947950-fa07a98d237f?w=600",
                CreatedAt = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = 2,
                Name = "Laptop Computer",
                Description = "Reliable laptop suitable for student assignments.",
                Price = 350.00m,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1496181133206-80ce9b88a853?w=600",
                CreatedAt = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = 3,
                Name = "Student Backpack",
                Description = "Spacious backpack for books and everyday essentials.",
                Price = 18.00m,
                Category = "Accessories",
                ImageUrl = "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?w=600",
                CreatedAt = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = 4,
                Name = "Wireless Headphones",
                Description = "Comfortable headphones for studying and listening.",
                Price = 30.00m,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=600",
                CreatedAt = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = 5,
                Name = "Scientific Calculator",
                Description = "Useful calculator for mathematics and science students.",
                Price = 22.00m,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1587145820266-a5951ee6f620?w=600",
                CreatedAt = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = 6,
                Name = "Study Stationery Set",
                Description = "Essential stationery supplies for everyday study.",
                Price = 15.00m,
                Category = "Accessories",
                ImageUrl = "https://images.unsplash.com/photo-1455390582262-044cdead277a?w=600",
                CreatedAt = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = 7,
                Name = "Keyboard and Mouse",
                Description = "Computer accessories for studying and productivity.",
                Price = 28.00m,
                Category = "Electronics",
                ImageUrl = "https://images.unsplash.com/photo-1587829741301-dc798b83add3?w=600",
                CreatedAt = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)
            },
            new Product
            {
                Id = 8,
                Name = "Business Studies Book",
                Description = "Study resource for business and management students.",
                Price = 20.00m,
                Category = "Textbooks",
                ImageUrl = "https://images.unsplash.com/photo-1543002588-bfa74002ed7e?w=600",
                CreatedAt = new DateTime(2026, 12, 4, 0, 0, 0, DateTimeKind.Utc)
            }
        );

        // Configure new Listings.
        var listing = modelBuilder.Entity<Listing>();

        listing.Property(item => item.Name).HasMaxLength(120);
        listing.Property(item => item.Description).HasMaxLength(2000);
        listing.Property(item => item.ExternalCoverImageUrl).HasMaxLength(2048);
        listing.Property(item => item.Price).HasPrecision(10, 2);
        listing.Property(item => item.Version).IsConcurrencyToken();

        listing.HasIndex(item => new { item.OwnerId, item.Availability });
        listing.HasIndex(item => item.LegacyProductId).IsUnique();

        listing.HasOne<IdentityUser>()
            .WithMany()
            .HasForeignKey(item => item.OwnerId);

        // Configure listing images.
        var image = modelBuilder.Entity<ListingImage>();

        image.HasIndex(item => new { item.ListingId, item.Position })
            .IsUnique();

        image.Property(item => item.ContentType).HasMaxLength(32);
        image.Property(item => item.ExternalUrl).HasMaxLength(ListingImageUrls.MaximumUrlLength);
        listing.HasMany(item => item.Images)
            .WithOne()
            .HasForeignKey(item => item.ListingId);

        var cart = modelBuilder.Entity<CartItem>();
        cart.HasKey(item => new { item.BuyerId, item.ListingId });
        cart.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.BuyerId);
        cart.HasOne(item => item.Listing).WithMany().HasForeignKey(item => item.ListingId);

        var order = modelBuilder.Entity<DemoOrder>();
        order.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.BuyerId);
        order.HasMany(item => item.Items).WithOne().HasForeignKey(item => item.OrderId);

        var orderItem = modelBuilder.Entity<DemoOrderItem>();
        orderItem.ToTable("DemoOrderItems");
        orderItem.HasKey(item => new { item.OrderId, item.ListingId });
        orderItem.Property(item => item.Name).HasMaxLength(120);
        orderItem.Property(item => item.Price).HasPrecision(10, 2);
    }
}
