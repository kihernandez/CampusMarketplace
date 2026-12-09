using System.Security.Claims;
using CampusMarketplace.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusMarketplace.Web.Listings;

public sealed class ListingService(ApplicationDbContext database)
{
    public async Task<List<ListingSummary>> GetMineAsync(ClaimsPrincipal user) =>
        await OwnedBy(user)
            .OrderByDescending(item => item.UpdatedAt)
            .ThenByDescending(item => item.Id)
            .Select(item => new ListingSummary(item.Id, item.Name, item.Price, item.Availability,
                item.Images.OrderBy(image => image.Position)
                    .Select(image => image.ExternalUrl ?? "/listings/" + item.Id + "/image").FirstOrDefault()
                    ?? item.ExternalCoverImageUrl))
            .ToListAsync();

    public async Task<ListingDetails?> GetAsync(ClaimsPrincipal user, int id) =>
        await OwnedBy(user)
            .Where(item => item.Id == id)
            .Select(item => new ListingDetails(item.Id, item.Name, item.Description, item.Price,
                item.Category, item.Condition, item.Availability,
                item.Images.OrderBy(image => image.Position)
                    .Select(image => image.ExternalUrl ?? "/listings/" + item.Id + "/image/" + image.Id).ToList(),
                item.ExternalCoverImageUrl, item.Version))
            .SingleOrDefaultAsync();

    // =========================================================================
    // TEAM NOTE: Added GetPublicDetailsAsync for the Product Details Page (feat/product-details).
    // The existing GetAsync uses OwnedBy(user), which means it ONLY fetches listings 
    // created by the currently logged-in user. This new method queries the database 
    // directly so ANY user (including guests) can view the details of a product.
    // =========================================================================
    public async Task<ListingDetails?> GetPublicDetailsAsync(int id) =>
        await database.Listings
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new ListingDetails(item.Id, item.Name, item.Description, item.Price,
                item.Category, item.Condition, item.Availability,
                item.Images.OrderBy(image => image.Position)
                    .Select(image => image.ExternalUrl ?? "/listings/" + item.Id + "/image/" + image.Id).ToList(),
                item.ExternalCoverImageUrl, item.Version))
            .SingleOrDefaultAsync();
    // =========================================================================

    public async Task<ListingImage?> GetImageAsync(ClaimsPrincipal user, int id, int? imageId) =>
        await OwnedBy(user)
            .Where(item => item.Id == id)
            .SelectMany(item => item.Images)
            .Where(image => imageId == null || image.Id == imageId)
            .OrderBy(image => image.Position)
            .FirstOrDefaultAsync();

    public async Task CreateAsync(ClaimsPrincipal user, ListingInput input, IReadOnlyList<ListingImage> images)
    {
        var listing = new Listing { OwnerId = GetOwnerId(user), CreatedAt = DateTimeOffset.UtcNow };
        ApplyInput(listing, input);
        listing.Images.AddRange(images);
        database.Listings.Add(listing);
        await database.SaveChangesAsync();
    }

    public async Task<ListingChangeResult> UpdateAsync(
        ClaimsPrincipal user, int id, ListingInput input, IReadOnlyList<ListingImage> images)
    {
        var listings = OwnedBy(user).AsTracking();
        if (images.Count > 0)
        {
            listings = listings.Include(item => item.Images.OrderBy(image => image.Position));
        }

        var listing = await listings.SingleOrDefaultAsync(item => item.Id == id);
        if (listing is null)
        {
            return ListingChangeResult.NotFound;
        }

        if (listing.Version != input.Version)
        {
            return ListingChangeResult.Conflict;
        }

        ApplyInput(listing, input);
        if (images.Count > 0)
        {
            ReplaceImages(listing.Images, images);
            listing.ExternalCoverImageUrl = null;
        }

        return await SaveChangeAsync();
    }

    public async Task<ListingChangeResult> DeleteAsync(ClaimsPrincipal user, int id, Guid version)
    {
        var listing = await OwnedBy(user).SingleOrDefaultAsync(item => item.Id == id);
        if (listing is null)
        {
            return ListingChangeResult.NotFound;
        }

        if (listing.Version != version)
        {
            return ListingChangeResult.Conflict;
        }

        database.Listings.Remove(listing);
        return await SaveChangeAsync();
    }

    // TEAM NOTE: OwnedBy restricts queries to listings created by the current user.
    private IQueryable<Listing> OwnedBy(ClaimsPrincipal user)
    {
        var ownerId = GetOwnerId(user);
        return database.Listings.AsNoTracking().Where(item => item.OwnerId == ownerId);
    }

    private static string GetOwnerId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true &&
        user.FindFirstValue(ClaimTypes.NameIdentifier) is { Length: > 0 } id
            ? id
            : throw new UnauthorizedAccessException();

    private static void ApplyInput(Listing listing, ListingInput input)
    {
        listing.Name = input.Name.Trim();
        listing.Description = input.Description.Trim();
        listing.Price = input.Price!.Value;
        listing.Category = input.Category!.Value;
        listing.Condition = input.Condition!.Value;
        listing.Availability = input.Availability!.Value;
        listing.UpdatedAt = DateTimeOffset.UtcNow;
        listing.Version = Guid.NewGuid();
    }

    private static void ReplaceImages(List<ListingImage> current, IReadOnlyList<ListingImage> replacements)
    {
        var sharedCount = Math.Min(current.Count, replacements.Count);
        for (var index = 0; index < sharedCount; index++)
        {
            current[index].Content = replacements[index].Content;
            current[index].ContentType = replacements[index].ContentType;
            current[index].ExternalUrl = replacements[index].ExternalUrl;
        }

        current.RemoveRange(sharedCount, current.Count - sharedCount);
        current.AddRange(replacements.Skip(sharedCount));
    }

    private async Task<ListingChangeResult> SaveChangeAsync()
    {
        try
        {
            await database.SaveChangesAsync();
            return ListingChangeResult.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return ListingChangeResult.Conflict;
        }
    }
}

public sealed record ListingSummary(int Id, string Name, decimal Price, ListingAvailability Availability, string? CoverImageUrl);

public sealed record ListingDetails(int Id, string Name, string Description, decimal Price, ListingCategory Category,
    ListingCondition Condition, ListingAvailability Availability, IReadOnlyList<string> ImageUrls,
    string? ExternalCoverImageUrl, Guid Version)
{
    public IReadOnlyList<string> Gallery => ImageUrls.Count == 0 && ExternalCoverImageUrl is not null
        ? [ExternalCoverImageUrl]
        : ImageUrls;
}

public enum ListingChangeResult
{
    Saved,
    NotFound,
    Conflict
}