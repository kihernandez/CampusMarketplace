using System.ComponentModel.DataAnnotations;

namespace CampusMarketplace.Web.Models;

public class Product
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1000000)]
    public decimal Price { get; set; }

    [Required]
    [StringLength(50)]
    public string Category { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }
    // The Identity user who created this listing.
    public string? SellerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}