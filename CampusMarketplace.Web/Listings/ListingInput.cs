using System.ComponentModel.DataAnnotations;
using CampusMarketplace.Web.Data;

namespace CampusMarketplace.Web.Listings;

public sealed class ListingInput : IValidatableObject
{
    [Required, StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0.01", "99999999.99", ParseLimitsInInvariantCulture = true)]
    public decimal? Price { get; set; }

    [Required, EnumDataType(typeof(ListingCategory))]
    public ListingCategory? Category { get; set; }

    [Required, EnumDataType(typeof(ListingCondition))]
    public ListingCondition? Condition { get; set; }

    [Required, EnumDataType(typeof(ListingAvailability))]
    public ListingAvailability? Availability { get; set; }

    public Guid Version { get; set; }

    [StringLength(ListingImageUrls.MaximumInputLength)]
    public string? ImageUrls { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Price is decimal price && decimal.Round(price, 2) != price)
        {
            yield return new ValidationResult("Price can have up to two decimal places.", [nameof(Price)]);
        }
    }
}
