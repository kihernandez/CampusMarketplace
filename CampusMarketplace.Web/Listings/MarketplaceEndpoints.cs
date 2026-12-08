using System.Text.Json.Serialization;
using CampusMarketplace.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace CampusMarketplace.Web.Listings;

internal static class MarketplaceEndpoints
{
    public static void MapMarketplaceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var listings = endpoints.MapGroup("/api/listings").AllowAnonymous();
        listings.MapGet("", BrowseAsync);
        listings.MapGet("/{id:int}/image", GetCoverImageAsync);
    }

    private static async Task<IResult> BrowseAsync(
        string? search, string? category, string? sort, int? page, int? pageSize,
        ApplicationDbContext database, CancellationToken cancellationToken)
    {
        var pageNumber = page ?? 1;
        var size = pageSize ?? 24;
        if (pageNumber < 1)
        {
            return InvalidQuery("page", "Page must be at least 1.");
        }

        if (size is < 1 or > 100)
        {
            return InvalidQuery("pageSize", "Page size must be between 1 and 100.");
        }

        var query = AvailableListings(database);
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            if (search.Length > 200)
            {
                return InvalidQuery("search", "Search must be 200 characters or fewer.");
            }

            // Escape PostgreSQL LIKE metacharacters so the search is a literal substring.
            var escaped = search.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
            var pattern = $"%{escaped}%";
            query = query.Where(item => EF.Functions.ILike(item.Name, pattern, "!") ||
                                        EF.Functions.ILike(item.Description, pattern, "!"));
        }

        category = category?.Trim();
        if (!string.IsNullOrEmpty(category))
        {
            if (!Enum.TryParse<ListingCategory>(category, ignoreCase: true, out var selectedCategory) ||
                !Enum.IsDefined(selectedCategory) ||
                !string.Equals(category, selectedCategory.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return InvalidQuery("category", "Use Textbooks, Electronics, Accessories, Furniture, or Other.");
            }

            query = query.Where(item => item.Category == selectedCategory);
        }

        var ordered = sort?.Trim().ToLowerInvariant() switch
        {
            null or "" or "newest" => query.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id),
            "oldest" => query.OrderBy(item => item.CreatedAt).ThenBy(item => item.Id),
            "priceasc" => query.OrderBy(item => item.Price).ThenByDescending(item => item.Id),
            "pricedesc" => query.OrderByDescending(item => item.Price).ThenByDescending(item => item.Id),
            _ => null
        };
        if (ordered is null)
        {
            return InvalidQuery("sort", "Use newest, oldest, priceAsc, or priceDesc.");
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var offset = (long)(pageNumber - 1) * size;
        var items = offset >= totalCount
            ? []
            : await ordered.Skip((int)offset).Take(size)
                .Select(item => new MarketplaceListing(
                    item.Id, item.Name, item.Description, item.Price, item.Category, item.Condition, item.CreatedAt,
                    item.Images.OrderBy(image => image.Position)
                        .Select(image => image.ExternalUrl ?? "/api/listings/" + item.Id + "/image").FirstOrDefault()
                        ?? (item.ExternalCoverImageUrl != null ? "/api/listings/" + item.Id + "/image" : null),
                    "/cart/add/" + item.Id))
                .ToListAsync(cancellationToken);

        return Results.Ok(new MarketplacePage(items, pageNumber, size, totalCount));
    }

    private static async Task<IResult> GetCoverImageAsync(
        int id, HttpContext context, ApplicationDbContext database, CancellationToken cancellationToken)
    {
        var cover = await AvailableListings(database)
            .Where(item => item.Id == id)
            .Select(item => new
            {
                item.ExternalCoverImageUrl,
                Image = item.Images.OrderBy(image => image.Position).FirstOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        context.Response.Headers.CacheControl = "no-store";
        if (cover?.Image is { Content: not null, ContentType: not null } image)
        {
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(image.Content, image.ContentType);
        }

        if (Uri.TryCreate(cover?.ExternalCoverImageUrl, UriKind.Absolute, out var url) &&
            url.Scheme == Uri.UriSchemeHttps && url.Host == "images.unsplash.com" && url.IsDefaultPort &&
            string.IsNullOrEmpty(url.UserInfo))
        {
            return Results.Redirect(url.AbsoluteUri);
        }

        return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Listing image not found");
    }

    private static IQueryable<Listing> AvailableListings(ApplicationDbContext database) =>
        database.Listings.AsNoTracking().Where(item => item.Availability == ListingAvailability.Available);

    private static IResult InvalidQuery(string parameter, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [parameter] = [message] });
}

internal sealed record MarketplacePage(List<MarketplaceListing> Items, int Page, int PageSize, int TotalCount);

internal sealed record MarketplaceListing(
    int Id, string Name, string Description, decimal Price,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ListingCategory>))] ListingCategory Category,
    [property: JsonConverter(typeof(JsonStringEnumConverter<ListingCondition>))] ListingCondition Condition,
    DateTimeOffset CreatedAt, string? CoverImageUrl, string AddToCartUrl);
