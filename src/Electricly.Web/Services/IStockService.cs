using Electricly.Web.Models;

namespace Electricly.Web.Services;

/// <summary>
/// Stok, sipariş oluşturulurken rezerve edilir (ürün stoğundan düşülür). Ödeme tamamlanmaz,
/// sipariş iptal edilir veya iade onaylanırsa rezervasyon serbest bırakılır. Order.StockRestored
/// bayrağı sayesinde aynı sipariş için stok iki kez geri verilmez.
/// </summary>
public interface IStockService
{
    /// <summary>Rezervasyonu serbest bırakır. Zaten serbest bırakılmışsa hiçbir şey yapmaz. Kaydetmez.</summary>
    void ReleaseReservation(Order order);

    /// <summary>
    /// Serbest bırakılmış bir siparişin stoğunu yeniden rezerve eder (ödeme tekrar denendiğinde).
    /// Stok yetersizse ürün adıyla birlikte hata döner. Kaydetmez.
    /// </summary>
    (bool Success, string? ErrorMessage) TryReserveAgain(Order order);
}
