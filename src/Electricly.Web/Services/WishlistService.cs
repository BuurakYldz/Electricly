using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class WishlistService(ApplicationDbContext context) : IWishlistService
{
    public Task<List<Product>> GetWishlistAsync(string userId) =>
        context.WishlistItems.AsNoTracking()
            .Where(w => w.UserId == userId)
            .OrderByDescending(w => w.CreatedAt)
            .Include(w => w.Product).ThenInclude(p => p.Category)
            .Select(w => w.Product)
            .ToListAsync();

    public async Task<HashSet<int>> GetWishlistedProductIdsAsync(string userId, IEnumerable<int> productIds)
    {
        var idList = productIds.ToList();
        var wishlisted = await context.WishlistItems.AsNoTracking()
            .Where(w => w.UserId == userId && idList.Contains(w.ProductId))
            .Select(w => w.ProductId)
            .ToListAsync();

        return wishlisted.ToHashSet();
    }

    public Task<bool> IsInWishlistAsync(string userId, int productId) =>
        context.WishlistItems.AnyAsync(w => w.UserId == userId && w.ProductId == productId);

    public async Task AddAsync(string userId, int productId)
    {
        if (await IsInWishlistAsync(userId, productId))
        {
            return;
        }

        context.WishlistItems.Add(new WishlistItem { UserId = userId, ProductId = productId });
        await context.SaveChangesAsync();
    }

    public async Task RemoveAsync(string userId, int productId)
    {
        var item = await context.WishlistItems.FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId);
        if (item is null)
        {
            return;
        }

        context.WishlistItems.Remove(item);
        await context.SaveChangesAsync();
    }
}
