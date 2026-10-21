using Electricly.Web.Models;

namespace Electricly.Web.Services;

public class StockService : IStockService
{
    public void ReleaseReservation(Order order)
    {
        if (order.StockRestored)
        {
            return;
        }

        foreach (var item in order.Items)
        {
            if (item.Product is not null)
            {
                item.Product.StockQuantity += item.Quantity;
            }
        }

        order.StockRestored = true;
    }

    public (bool Success, string? ErrorMessage) TryReserveAgain(Order order)
    {
        if (!order.StockRestored)
        {
            return (true, null);
        }

        foreach (var item in order.Items)
        {
            if (item.Product is not null && item.Quantity > item.Product.StockQuantity)
            {
                return (false, $"'{item.ProductName}' için yeterli stok kalmadı; siparişi tamamlayamıyoruz.");
            }
        }

        foreach (var item in order.Items)
        {
            if (item.Product is not null)
            {
                item.Product.StockQuantity -= item.Quantity;
            }
        }

        order.StockRestored = false;
        return (true, null);
    }
}
