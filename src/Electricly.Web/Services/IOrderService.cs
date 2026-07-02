using Electricly.Web.Models;

namespace Electricly.Web.Services;

public class ShippingInfo
{
    public string FullName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}

public interface IOrderService
{
    Task<Order> CreateOrderFromCartAsync(string userId, ShippingInfo shippingInfo);
    Task<List<Order>> GetOrdersForUserAsync(string userId);
    Task<Order?> GetOrderAsync(int orderId, string? userId);
    Task<List<Order>> GetAllOrdersAsync();
    Task UpdateOrderStatusAsync(int orderId, OrderStatus status);
}
