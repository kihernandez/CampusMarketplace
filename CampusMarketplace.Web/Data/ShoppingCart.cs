namespace CampusMarketplace.Web.Data;

public sealed class CartItem
{
    public string BuyerId { get; set; } = string.Empty;
    public int ListingId { get; set; }
    public Listing Listing { get; set; } = null!;
}

public sealed class DemoOrder
{
    public Guid Id { get; set; }
    public string BuyerId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public List<DemoOrderItem> Items { get; set; } = [];
}

public sealed class DemoOrderItem
{
    public Guid OrderId { get; set; }
    public int ListingId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
