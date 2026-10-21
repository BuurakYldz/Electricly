using Electricly.Web.Models;

namespace Electricly.Web.Helpers;

public static class OrderStatusBadge
{
    public static string CssClass(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "bg-secondary",
        OrderStatus.Processing => "bg-info text-dark",
        OrderStatus.Shipped => "bg-amber text-dark",
        OrderStatus.Delivered => "bg-success",
        OrderStatus.Cancelled => "bg-danger",
        OrderStatus.Returned => "bg-dark",
        _ => "bg-secondary"
    };

    public static string Label(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Beklemede",
        OrderStatus.Processing => "Hazırlanıyor",
        OrderStatus.Shipped => "Kargoda",
        OrderStatus.Delivered => "Teslim Edildi",
        OrderStatus.Cancelled => "İptal Edildi",
        OrderStatus.Returned => "İade Edildi",
        _ => status.ToString()
    };
}
