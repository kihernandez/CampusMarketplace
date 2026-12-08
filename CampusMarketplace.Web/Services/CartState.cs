using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace CampusMarketplace.Web.Services;

public sealed class CartState(AuthenticationStateProvider authentication, CartService cart, IJSRuntime browser)
{
    public const int GuestLimit = 50;

    private HashSet<int> guestIds = [];
    private Task? initialization;

    public int Count { get; private set; }
    public event Action? Changed;

    public async Task<string?> GetBuyerIdAsync()
    {
        var user = (await authentication.GetAuthenticationStateAsync()).User;
        return user.Identity?.IsAuthenticated == true ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;
    }

    public async Task RefreshAsync()
    {
        var buyerId = await GetBuyerIdAsync();
        var count = buyerId is null ? guestIds.Count : await cart.CountAsync(buyerId);
        if (Count != count)
        {
            Count = count;
            Changed?.Invoke();
        }
    }

    // Browser storage is available once an interactive component has rendered.
    public Task InitializeAsync() => initialization ??= LoadAsync();

    private async Task LoadAsync()
    {
        guestIds = (await browser.InvokeAsync<int[]>("guestCart.load")).Where(id => id > 0).Take(GuestLimit).ToHashSet();
        var buyerId = await GetBuyerIdAsync();
        if (buyerId is not null && guestIds.Count > 0)
        {
            foreach (var listingId in guestIds)
            {
                await cart.AddAsync(buyerId, listingId);
            }

            guestIds.Clear();
            await SaveGuestCartAsync();
        }

        await RefreshAsync();
    }

    public async Task<List<CartListing>> GetItemsAsync()
    {
        await InitializeAsync();
        var buyerId = await GetBuyerIdAsync();
        return buyerId is null ? await cart.GetGuestItemsAsync(guestIds.ToArray()) : await cart.GetItemsAsync(buyerId);
    }

    public async Task<CartAddResult> AddAsync(int listingId)
    {
        await InitializeAsync();
        var buyerId = await GetBuyerIdAsync();
        if (buyerId is not null)
        {
            if (!await cart.AddAsync(buyerId, listingId))
            {
                return CartAddResult.Unavailable;
            }
        }
        else if (!guestIds.Contains(listingId))
        {
            if (guestIds.Count >= GuestLimit)
            {
                return CartAddResult.Full;
            }

            if (await cart.GetAvailableListingAsync(null, listingId) is null)
            {
                return CartAddResult.Unavailable;
            }

            guestIds.Add(listingId);
            await SaveGuestCartAsync();
        }

        await RefreshAsync();
        return CartAddResult.Added;
    }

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

        await RefreshAsync();
    }

    private ValueTask SaveGuestCartAsync() => browser.InvokeVoidAsync("guestCart.save", guestIds.ToArray());
}

public enum CartAddResult
{
    Added,
    Unavailable,
    Full
}
