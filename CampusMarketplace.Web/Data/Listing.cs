namespace CampusMarketplace.Web.Data;

public sealed class Listing
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public int? LegacyProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public ListingCategory Category { get; set; }
    public ListingCondition Condition { get; set; }
    public ListingAvailability Availability { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Guid Version { get; set; }
    public string? ExternalCoverImageUrl { get; set; }
    public List<ListingImage> Images { get; set; } = [];
}

public sealed class ListingImage
{
    public int Id { get; set; }
    public int ListingId { get; set; }
    public int Position { get; set; }
    public string? ExternalUrl { get; set; }
    public string? ContentType { get; set; }
    public byte[]? Content { get; set; }
}

public enum ListingCategory
{
    Textbooks = 1,
    Electronics,
    Accessories,
    Furniture,
    Other
}

public enum ListingCondition
{
    New = 1,
    LikeNew,
    Good,
    Fair,
    Poor,
    Unspecified
}

public enum ListingAvailability
{
    Available = 1,
    Sold,
    Unavailable
}
