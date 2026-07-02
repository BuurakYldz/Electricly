using Electricly.Web.Models;

namespace Electricly.Web.Services;

public interface ICartService
{
    Task<Cart> GetOrCreateCartAsync(string userId);
    Task AddToCartAsync(string userId, int productId, int quantity);
    Task UpdateQuantityAsync(string userId, int cartItemId, int quantity);
    Task RemoveFromCartAsync(string userId, int cartItemId);
    Task<int> GetCartItemCountAsync(string userId);
    Task ClearCartAsync(string userId);
    Task SetCouponAsync(string userId, string? couponCode);
}
