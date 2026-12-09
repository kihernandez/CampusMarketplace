
using CampusMarketplace.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusMarketplace.Web.Services;

/// <summary>
/// Handles database operations for shopping carts, including retrieving items,
/// adding and removing listings, validating checkout, and creating demo orders.
/// A separate database context is created for each operation to avoid sharing
/// EF Core contexts across concurrent Blazor requests.
/// </summary>
public sealed class CartService(IDbContextFactory<ApplicationDbContext> factory)
{
    /// <summary>
    /// Returns the number of items currently stored in a buyer's cart.
    /// </summary>
    public async Task<int> CountAsync(string buyerId)
    {
        await using var database = await factory.CreateDbContextAsync();
        return await ForBuyer(database, buyerId).CountAsync();
    }

    /// <summary>
    /// Retrieves a buyer's cart items, including listing details and whether
    /// each listing is still available for that buyer to purchase.
    /// </summary>
    public async Task<List<CartListing>> GetItemsAsync(string buyerId)
    {
        await using var database = await factory.CreateDbContextAsync();
        return await ForBuyer(database, buyerId)
            .OrderBy(item => item.ListingId)
            .Select(item => new CartListing(item.ListingId, item.Listing.Name, item.Listing.Price,
                item.Listing.Availability == ListingAvailability.Available && item.Listing.OwnerId != buyerId,
                item.Listing.Images.OrderBy(image => image.Position)
                    .Select(image => image.ExternalUrl ?? "/api/listings/" + item.ListingId + "/image").FirstOrDefault()
                    ?? (item.Listing.ExternalCoverImageUrl != null ? "/api/listings/" + item.ListingId + "/image" : null),
                item.Listing.Version))
            .ToListAsync();
    }

    /// <summary>
    /// Retrieves listings for a guest cart using the listing IDs stored in the browser.
    /// Missing listings are represented by placeholder entries so that users can
    /// identify and remove items that are no longer available.
    /// </summary>
    public async Task<List<CartListing>> GetGuestItemsAsync(int[] listingIds)
    {
        if (listingIds.Length == 0)
        {
            return [];
        }

        await using var database = await factory.CreateDbContextAsync();
        var items = await ProjectListings(database.Listings.AsNoTracking().Where(item => listingIds.Contains(item.Id)), null)
            .ToDictionaryAsync(item => item.Id);

        return listingIds.Select(id => items.TryGetValue(id, out var item)
            ? item
            : new CartListing(id, "Removed listing", 0, false, null, Guid.Empty)).ToList();
    }

    /// <summary>
    /// Retrieves a listing only when it is currently available.
    /// The CanBuy property also prevents a seller from purchasing their own listing.
    /// </summary>
    public async Task<CartListing?> GetAvailableListingAsync(string? buyerId, int listingId)
    {
        await using var database = await factory.CreateDbContextAsync();
        return await ProjectListings(database.Listings.AsNoTracking()
                .Where(item => item.Id == listingId && item.Availability == ListingAvailability.Available), buyerId)
            .SingleOrDefaultAsync();
    }

    /// <summary>
    /// Projects listing database records into the smaller CartListing model
    /// used by cart pages. Image URLs are selected using the listing's first
    /// positioned image, with the cover image endpoint as a fallback.
    /// </summary>
    private static IQueryable<CartListing> ProjectListings(IQueryable<Listing> listings, string? buyerId) =>
        listings.Select(item => new CartListing(item.Id, item.Name, item.Price,
                item.Availability == ListingAvailability.Available && (buyerId == null || item.OwnerId != buyerId),
                item.Images.OrderBy(image => image.Position)
                    .Select(image => image.ExternalUrl ?? "/api/listings/" + item.Id + "/image").FirstOrDefault()
                    ?? (item.ExternalCoverImageUrl != null ? "/api/listings/" + item.Id + "/image" : null),
                item.Version));

    /// <summary>
    /// Adds an eligible listing to a signed-in buyer's cart.
    /// A transaction and database locks protect the operation from conflicting
    /// cart changes and listing availability changes.
    /// Returns false when the listing is unavailable or belongs to the buyer.
    /// </summary>
    public async Task<bool> AddAsync(string buyerId, int listingId)
    {
        await using var database = await factory.CreateDbContextAsync();
        await using var transaction = await database.Database.BeginTransactionAsync();

        // Serialize cart changes for this buyer, including changes from other tabs.
        await LockBuyerAsync(database, buyerId);

        // Keep the listing valid until the cart entry's foreign key is saved.
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT "Id" FROM "Listings" WHERE "Id" = {listingId} FOR SHARE
            """);

        // A buyer cannot purchase their own listing or add an unavailable listing.
        var eligible = await database.Listings.AnyAsync(item => item.Id == listingId &&
            item.OwnerId != buyerId && item.Availability == ListingAvailability.Available);

        if (!eligible)
        {
            return false;
        }

        // Avoid creating duplicate cart entries for the same buyer and listing.
        if (!await ForBuyer(database, buyerId).AnyAsync(item => item.ListingId == listingId))
        {
            database.CartItems.Add(new CartItem { BuyerId = buyerId, ListingId = listingId });
            await database.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return true;
    }

    /// <summary>
    /// Removes a listing from a signed-in buyer's cart.
    /// The buyer lock prevents conflicting cart mutations from running simultaneously.
    /// </summary>
    public async Task RemoveAsync(string buyerId, int listingId)
    {
        await using var database = await factory.CreateDbContextAsync();
        await using var transaction = await database.Database.BeginTransactionAsync();

        await LockBuyerAsync(database, buyerId);
        await ForBuyer(database, buyerId).Where(item => item.ListingId == listingId).ExecuteDeleteAsync();

        await transaction.CommitAsync();
    }

    /// <summary>
    /// Validates the buyer's cart against the items they reviewed before checkout.
    /// If validation succeeds, creates a demo order, marks its listings as sold,
    /// and removes the purchased items from the cart in one database transaction.
    /// Returns false if the cart is empty, changed, or contains an ineligible listing.
    /// </summary>
    public async Task<bool> CheckoutAsync(string buyerId, Guid orderId, IReadOnlyList<CartListing> reviewedItems)
    {
        await using var database = await factory.CreateDbContextAsync();
        await using var transaction = await database.Database.BeginTransactionAsync();

        await LockBuyerAsync(database, buyerId);

        // Treat a repeated request with the same order ID as already completed.
        if (await database.DemoOrders.AnyAsync(order => order.Id == orderId && order.BuyerId == buyerId))
        {
            return true;
        }

        var cart = await ForBuyer(database, buyerId).OrderBy(item => item.ListingId)
            .Include(item => item.Listing).ToListAsync();

        if (cart.Count == 0 || cart.Count != reviewedItems.Count)
        {
            return false;
        }

        // Confirm that every listing still matches what the buyer reviewed.
        // Version checks help detect changes made after the cart was displayed.
        for (var index = 0; index < cart.Count; index++)
        {
            var listing = cart[index].Listing;
            var reviewed = reviewedItems[index];

            if (listing.Id != reviewed.Id || listing.Version != reviewed.Version ||
                listing.Availability != ListingAvailability.Available || listing.OwnerId == buyerId)
            {
                return false;
            }
        }

        var now = DateTimeOffset.UtcNow;
        var order = new DemoOrder { Id = orderId, BuyerId = buyerId, CreatedAt = now };

        // Save a snapshot of each purchased listing and update its availability.
        foreach (var item in cart)
        {
            var listing = item.Listing;
            order.Items.Add(new DemoOrderItem { ListingId = listing.Id, Name = listing.Name, Price = listing.Price });
            listing.Availability = ListingAvailability.Sold;
            listing.UpdatedAt = now;
            listing.Version = Guid.NewGuid();
        }

        database.DemoOrders.Add(order);
        database.CartItems.RemoveRange(cart);

        try
        {
            await database.SaveChangesAsync();
            await transaction.CommitAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another operation changed a listing during checkout.
            // The transaction is disposed without committing these changes.
            return false;
        }
    }

    /// <summary>
    /// Retrieves a previously created demo order belonging to the specified buyer.
    /// Order items are included and sorted by listing ID for consistent display.
    /// </summary>
    public async Task<DemoOrder?> GetOrderAsync(string buyerId, Guid orderId)
    {
        await using var database = await factory.CreateDbContextAsync();
        return await database.DemoOrders.AsNoTracking()
            .Include(order => order.Items.OrderBy(item => item.ListingId))
            .SingleOrDefaultAsync(order => order.Id == orderId && order.BuyerId == buyerId);
    }

    /// <summary>
    /// Creates the base query for cart entries belonging to one buyer.
    /// Keeping this query in one place ensures cart operations use the same ownership filter.
    /// </summary>
    private static IQueryable<CartItem> ForBuyer(ApplicationDbContext database, string buyerId) =>
        database.CartItems.Where(item => item.BuyerId == buyerId);

    /// <summary>
    /// Locks the buyer's database account row before modifying their cart.
    /// This serializes cart mutations for the same buyer across browser tabs
    /// and application instances.
    /// </summary>
    private static Task<int> LockBuyerAsync(ApplicationDbContext database, string buyerId) =>
        database.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT "Id" FROM "AspNetUsers" WHERE "Id" = {buyerId} FOR UPDATE
            """);
}

/// <summary>
/// Lightweight information about a listing displayed in a shopping cart.
/// CanBuy indicates whether the current buyer is eligible to purchase it.
/// Version is used to detect listing changes between cart review and checkout.
/// </summary>
public sealed record CartListing(
    int Id,
    string Name,
    decimal Price,
    bool CanBuy,
    string? CoverImageUrl,
    Guid Version);
