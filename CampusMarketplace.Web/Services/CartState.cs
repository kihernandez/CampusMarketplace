
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace CampusMarketplace.Web.Services;

/// <summary>
/// Maintains the shopping cart state for both guest visitors and authenticated users.
/// Guest cart items are stored in browser storage, while authenticated users' carts
/// are managed through the database-backed CartService.
/// </summary>
public sealed class CartState(
    AuthenticationStateProvider authentication,
    CartService cart,
    IJSRuntime browser)
{
    // Maximum number of listings a guest can keep in their shopping cart.
    public const int GuestLimit = 50;

    // Stores listing IDs for visitors who have not signed in.
    private HashSet<int> guestIds = [];

    // Ensures browser storage and the initial cart state are loaded only once.
    private Task? initialization;

    /// <summary>
    /// Gets the current number of items in the shopping cart.
    /// </summary>
    public int Count { get; private set; }

    /// <summary>
    /// Notifies subscribed components when the cart count changes.
    /// </summary>
    public event Action? Changed;

    /// <summary>
    /// Retrieves the authenticated user's ID.
    /// Returns null when the current visitor is not signed in.
    /// </summary>
    public async Task<string?> GetBuyerIdAsync()
    {
        var user = (await authentication.GetAuthenticationStateAsync()).User;

        return user.Identity?.IsAuthenticated == true
            ? user.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
    }

    /// <summary>
    /// Refreshes the displayed cart count using browser storage for guests
    /// or the database for authenticated users.
    /// Notifies subscribed components only when the count changes.
    /// </summary>
    public async Task RefreshAsync()
    {
        var buyerId = await GetBuyerIdAsync();

        var count = buyerId is null
            ? guestIds.Count
            : await cart.CountAsync(buyerId);

        if (Count != count)
        {
            Count = count;
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Initializes the cart once browser storage becomes available.
    /// This method should be called after an interactive component renders.
    /// </summary>
    public Task InitializeAsync() => initialization ??= LoadAsync();

    /// <summary>
    /// Loads saved guest cart items from browser storage.
    /// If the visitor is authenticated, guest items are merged into
    /// their database cart and the temporary guest cart is cleared.
    /// </summary>
    private async Task LoadAsync()
    {
        // Load valid listing IDs and enforce the guest cart size limit.
        guestIds = (await browser.InvokeAsync<int[]>("guestCart.load"))
            .Where(id => id > 0)
            .Take(GuestLimit)
            .ToHashSet();

        var buyerId = await GetBuyerIdAsync();

        // Transfer guest cart items into the authenticated user's cart.
        if (buyerId is not null && guestIds.Count > 0)
        {
            foreach (var listingId in guestIds)
            {
                await cart.AddAsync(buyerId, listingId);
            }

            // Clear browser storage after the merge is complete.
            guestIds.Clear();
            await SaveGuestCartAsync();
        }

        // Update the navigation cart count after initialization.
        await RefreshAsync();
    }

    /// <summary>
    /// Retrieves the current cart items.
    /// Guests receive items from their browser-stored listing IDs,
    /// while authenticated users receive items from the database.
    /// </summary>
    public async Task<List<CartListing>> GetItemsAsync()
    {
        await InitializeAsync();

        var buyerId = await GetBuyerIdAsync();

        return buyerId is null
            ? await cart.GetGuestItemsAsync(guestIds.ToArray())
            : await cart.GetItemsAsync(buyerId);
    }

    /// <summary>
    /// Adds a listing to the appropriate shopping cart.
    /// Validates listing availability and prevents guests from exceeding
    /// the maximum number of permitted cart items.
    /// </summary>
    public async Task<CartAddResult> AddAsync(int listingId)
    {
        await InitializeAsync();

        var buyerId = await GetBuyerIdAsync();

        if (buyerId is not null)
        {
            // The database service validates listing availability and ownership.
            if (!await cart.AddAsync(buyerId, listingId))
            {
                return CartAddResult.Unavailable;
            }
        }
        else if (!guestIds.Contains(listingId))
        {
            // Prevent guest visitors from exceeding the cart item limit.
            if (guestIds.Count >= GuestLimit)
            {
                return CartAddResult.Full;
            }

            // Guests may only add listings that are currently available
            // and eligible for purchase.
            if (await cart.GetAvailableListingAsync(null, listingId) is null)
            {
                return CartAddResult.Unavailable;
            }

            // Store the listing ID and persist the updated guest cart.
            guestIds.Add(listingId);
            await SaveGuestCartAsync();
        }

        // Notify subscribed components if the cart count has changed.
        await RefreshAsync();

        return CartAddResult.Added;
    }

    /// <summary>
    /// Removes a listing from the current user's cart.
    /// Updates browser storage for guests or the database for authenticated users.
    /// </summary>
    public async Task RemoveAsync(int listingId)
    {
        await InitializeAsync();

        var buyerId = await GetBuyerIdAsync();

        if (buyerId is not null)
        {
            await cart.RemoveAsync(buyerId, listingId);
        }
        else if (guestIds.Remove(listingId))
        {
            await SaveGuestCartAsync();
        }

        // Keep the navigation cart count synchronized after removal.
        await RefreshAsync();
    }

    /// <summary>
    /// Saves the current guest cart listing IDs to browser storage.
    /// </summary>
    private ValueTask SaveGuestCartAsync() =>
        browser.InvokeVoidAsync("guestCart.save", guestIds.ToArray());
}

/// <summary>
/// Represents the possible results of attempting to add a listing to a cart.
/// </summary>
public enum CartAddResult
{
    Added,
    Unavailable,
    Full
}
