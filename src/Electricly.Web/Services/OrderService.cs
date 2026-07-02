using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class OrderService(ApplicationDbContext context, ICouponService couponService) : IOrderService
{
    public async Task<Order> CreateOrderFromCartAsync(string userId, ShippingInfo shippingInfo)
    {
        var cart = await context.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null || cart.Items.Count == 0)
        {
            throw new InvalidOperationException("Sepetiniz boş.");
        }

        foreach (var item in cart.Items)
        {
            if (item.Quantity > item.Product.StockQuantity)
            {
                throw new InvalidOperationException($"'{item.Product.Name}' için yeterli stok yok.");
            }
        }

        var coupon = cart.CouponCode is null ? null : await couponService.ValidateAsync(cart.CouponCode);

        await using var transaction = await context.Database.BeginTransactionAsync();

        var order = new Order
        {
            OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
            UserId = userId,
            Status = OrderStatus.Pending,
            ShippingFullName = shippingInfo.FullName,
            ShippingAddress = shippingInfo.Address,
            ShippingCity = shippingInfo.City,
            ShippingPostalCode = shippingInfo.PostalCode,
            ShippingPhone = shippingInfo.Phone,
            CouponCode = coupon?.Code
        };

        foreach (var item in cart.Items)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = item.Product.Name,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity
            });

            item.Product.StockQuantity -= item.Quantity;
        }

        var subtotal = order.Items.Sum(i => i.UnitPrice * i.Quantity);
        order.DiscountAmount = coupon is null ? 0 : Math.Round(subtotal * coupon.DiscountPercentage / 100, 2);
        order.TotalAmount = subtotal - order.DiscountAmount;

        context.Orders.Add(order);
        context.CartItems.RemoveRange(cart.Items);
        cart.CouponCode = null;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return order;
    }

    public Task<List<Order>> GetOrdersForUserAsync(string userId) =>
        context.Orders.AsNoTracking().Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public Task<Order?> GetOrderAsync(int orderId, string? userId)
    {
        var query = context.Orders.AsNoTracking().Include(o => o.Items).Where(o => o.Id == orderId);
        if (userId is not null)
        {
            query = query.Where(o => o.UserId == userId);
        }

        return query.FirstOrDefaultAsync();
    }

    public Task<List<Order>> GetAllOrdersAsync() =>
        context.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.User)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public async Task UpdateOrderStatusAsync(int orderId, OrderStatus status)
    {
        var order = await context.Orders.FindAsync(orderId);
        if (order is null)
        {
            return;
        }

        order.Status = status;
        await context.SaveChangesAsync();
    }
}
