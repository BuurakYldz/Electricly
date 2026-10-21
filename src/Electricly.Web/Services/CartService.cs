using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class CartService(ApplicationDbContext context) : ICartService
{
    public async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await context.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            context.Carts.Add(cart);
            await context.SaveChangesAsync();
        }

        return cart;
    }

    public async Task AddToCartAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1)
        {
            quantity = 1;
        }

        var product = await context.Products.FindAsync(productId) ?? throw new InvalidOperationException("Ürün bulunamadı.");
        if (!product.IsActive || product.ApprovalStatus != ProductApprovalStatus.Approved)
        {
            throw new InvalidOperationException("Bu ürün şu anda satışta değil.");
        }

        var cart = await GetOrCreateCartAsync(userId);

        var existingItem = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (existingItem is not null)
        {
            existingItem.Quantity += quantity;
        }
        else
        {
            context.CartItems.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = productId,
                Quantity = quantity,
                UnitPrice = product.Price
            });
        }

        await context.SaveChangesAsync();
    }

    public async Task UpdateQuantityAsync(string userId, int cartItemId, int quantity)
    {
        var item = await GetOwnedCartItemAsync(userId, cartItemId);
        if (item is null)
        {
            return;
        }

        if (quantity < 1)
        {
            context.CartItems.Remove(item);
        }
        else
        {
            item.Quantity = quantity;
        }

        await context.SaveChangesAsync();
    }

    public async Task RemoveFromCartAsync(string userId, int cartItemId)
    {
        var item = await GetOwnedCartItemAsync(userId, cartItemId);
        if (item is null)
        {
            return;
        }

        context.CartItems.Remove(item);
        await context.SaveChangesAsync();
    }

    public async Task<int> GetCartItemCountAsync(string userId) =>
        await context.CartItems.Where(i => i.Cart.UserId == userId).SumAsync(i => (int?)i.Quantity) ?? 0;

    public async Task ClearCartAsync(string userId)
    {
        var cart = await context.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart is null)
        {
            return;
        }

        context.CartItems.RemoveRange(cart.Items);
        cart.CouponCode = null;
        await context.SaveChangesAsync();
    }

    public async Task SetCouponAsync(string userId, string? couponCode)
    {
        var cart = await GetOrCreateCartAsync(userId);
        cart.CouponCode = couponCode;
        await context.SaveChangesAsync();
    }

    private Task<CartItem?> GetOwnedCartItemAsync(string userId, int cartItemId) =>
        context.CartItems.FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart.UserId == userId);
}
