using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace CampusMarketplace.Web.Services;

public sealed class CartState(AuthenticationStateProvider authentication, CartService cart)
{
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
        var count = buyerId is null ? 0 : await cart.CountAsync(buyerId);
        if (Count != count)
        {
            Count = count;
            Changed?.Invoke();
        }
    }
}
