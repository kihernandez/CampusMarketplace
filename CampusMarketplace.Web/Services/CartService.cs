using CampusMarketplace.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusMarketplace.Web.Services;

public sealed class CartService(IDbContextFactory<ApplicationDbContext> factory)
{
    public async Task<int> CountAsync(string buyerId)
    {
        await using var database = await factory.CreateDbContextAsync();
        return await ForBuyer(database, buyerId).CountAsync();
    }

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

    public async Task<CartListing?> GetAvailableListingAsync(string? buyerId, int listingId)
    {
        await using var database = await factory.CreateDbContextAsync();
        return await ProjectListings(database.Listings.AsNoTracking()
                .Where(item => item.Id == listingId && item.Availability == ListingAvailability.Available), buyerId)
            .SingleOrDefaultAsync();
    }

    private static IQueryable<CartListing> ProjectListings(IQueryable<Listing> listings, string? buyerId) =>
        listings.Select(item => new CartListing(item.Id, item.Name, item.Price,
                item.Availability == ListingAvailability.Available && (buyerId == null || item.OwnerId != buyerId),
                item.Images.OrderBy(image => image.Position)
                    .Select(image => image.ExternalUrl ?? "/api/listings/" + item.Id + "/image").FirstOrDefault()
                    ?? (item.ExternalCoverImageUrl != null ? "/api/listings/" + item.Id + "/image" : null),
                item.Version));

    public async Task<bool> AddAsync(string buyerId, int listingId)
    {
        await using var database = await factory.CreateDbContextAsync();
        await using var transaction = await database.Database.BeginTransactionAsync();
        await LockBuyerAsync(database, buyerId);

        // Keep the listing valid until the cart entry's foreign key is saved.
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT "Id" FROM "Listings" WHERE "Id" = {listingId} FOR SHARE
            """);
        var eligible = await database.Listings.AnyAsync(item => item.Id == listingId &&
            item.OwnerId != buyerId && item.Availability == ListingAvailability.Available);
        if (!eligible)
        {
            return false;
        }

        if (!await ForBuyer(database, buyerId).AnyAsync(item => item.ListingId == listingId))
        {
            database.CartItems.Add(new CartItem { BuyerId = buyerId, ListingId = listingId });
            await database.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return true;
    }

    public async Task RemoveAsync(string buyerId, int listingId)
    {
        await using var database = await factory.CreateDbContextAsync();
        await using var transaction = await database.Database.BeginTransactionAsync();
        await LockBuyerAsync(database, buyerId);
        await ForBuyer(database, buyerId).Where(item => item.ListingId == listingId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
    }

    public async Task<bool> CheckoutAsync(string buyerId, Guid orderId, IReadOnlyList<CartListing> reviewedItems)
    {
        await using var database = await factory.CreateDbContextAsync();
        await using var transaction = await database.Database.BeginTransactionAsync();
        await LockBuyerAsync(database, buyerId);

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
            return false;
        }
    }

    public async Task<DemoOrder?> GetOrderAsync(string buyerId, Guid orderId)
    {
        await using var database = await factory.CreateDbContextAsync();
        return await database.DemoOrders.AsNoTracking()
            .Include(order => order.Items.OrderBy(item => item.ListingId))
            .SingleOrDefaultAsync(order => order.Id == orderId && order.BuyerId == buyerId);
    }

    private static IQueryable<CartItem> ForBuyer(ApplicationDbContext database, string buyerId) =>
        database.CartItems.Where(item => item.BuyerId == buyerId);

    // Serialize mutations to the same cart across browser tabs and app instances.
    private static Task<int> LockBuyerAsync(ApplicationDbContext database, string buyerId) =>
        database.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT "Id" FROM "AspNetUsers" WHERE "Id" = {buyerId} FOR UPDATE
            """);
}

public sealed record CartListing(int Id, string Name, decimal Price, bool CanBuy, string? CoverImageUrl, Guid Version);
