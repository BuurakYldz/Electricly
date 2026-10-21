using Electricly.Web.Models;

namespace Electricly.Web.Services;

/// <summary>Cayma hakkı süresi: teslimattan itibaren 14 gün (Mesafeli Sözleşmeler Yönetmeliği).</summary>
public static class RefundPolicy
{
    public const int ReturnWindowDays = 14;

    /// <summary>Kargoya verilmemiş sipariş müşteri tarafından tek taraflı iptal edilebilir.</summary>
    public static bool CanCancel(Order order) =>
        order.Status is OrderStatus.Pending or OrderStatus.Processing
        && order.PaymentStatus != PaymentStatus.Refunded;

    /// <summary>Süre teslim tarihinden işler; teslim tarihi bilinmiyorsa sipariş tarihi kullanılır.</summary>
    public static bool CanRequestReturn(Order order, DateTime utcNow) =>
        order.Status == OrderStatus.Delivered
        && order.PaymentStatus == PaymentStatus.Paid
        && (order.DeliveredAt ?? order.OrderDate).AddDays(ReturnWindowDays) >= utcNow;

    public static DateTime? ReturnDeadline(Order order) =>
        order.Status == OrderStatus.Delivered
            ? (order.DeliveredAt ?? order.OrderDate).AddDays(ReturnWindowDays)
            : null;
}

public interface IRefundService
{
    /// <summary>Müşterinin kargoya verilmemiş siparişi iptal etmesi — onay gerektirmez.</summary>
    Task<(bool Success, string Message)> CancelOrderAsync(int orderId, string userId, string reason);

    /// <summary>Teslim edilmiş sipariş için iade talebi oluşturur; satıcı onayı bekler.</summary>
    Task<(bool Success, string Message)> RequestReturnAsync(int orderId, string userId, string reason);

    Task<(bool Success, string Message)> ApproveAsync(int refundRequestId, int? companyId, string? note);
    Task<(bool Success, string Message)> RejectAsync(int refundRequestId, int? companyId, string? note);

    /// <summary>companyId verilirse yalnızca o firmanın siparişlerine ait talepler döner.</summary>
    Task<List<RefundRequest>> GetRequestsAsync(int? companyId, bool pendingOnly = false);

    Task<RefundRequest?> GetActiveRequestForOrderAsync(int orderId);
}
