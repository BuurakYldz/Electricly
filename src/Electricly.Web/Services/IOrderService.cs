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
    Task<List<Order>> CreateOrderFromCartAsync(string userId, ShippingInfo shippingInfo);
    Task<List<Order>> GetOrdersForUserAsync(string userId);
    Task<Order?> GetOrderAsync(int orderId, string? userId);
    Task<List<Order>> GetOrdersByGroupNumberAsync(string groupNumber, string? userId);
    Task<List<Order>> GetAllOrdersAsync();
    Task UpdateOrderStatusAsync(int orderId, OrderStatus status);
    Task<List<Order>> GetUnpaidOrdersByGroupAsync(string groupNumber, string userId);
    Task MarkGroupPaidAsync(string groupNumber, string provider, string transactionId, Dictionary<int, string>? itemTransactionIds = null);
    Task MarkGroupPaymentFailedAsync(string groupNumber);
    /// <summary>Ödeme tekrar denenirken serbest bırakılmış stoğu yeniden rezerve eder.</summary>
    Task<(bool Success, string? ErrorMessage)> TryReserveStockForPaymentAsync(string groupNumber, string userId);
}
