using Electricly.Web.Models;

namespace Electricly.Web.Services;

public interface IWishlistService
{
    Task<List<Product>> GetWishlistAsync(string userId);
    Task<HashSet<int>> GetWishlistedProductIdsAsync(string userId, IEnumerable<int> productIds);
    Task<bool> IsInWishlistAsync(string userId, int productId);
    Task AddAsync(string userId, int productId);
    Task RemoveAsync(string userId, int productId);
}
