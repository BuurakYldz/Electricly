namespace Electricly.Web.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }

    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal CommissionAmount { get; set; }

    // Ödeme kuruluşunun bu kalem için verdiği işlem numarası; teslimat onayı (para dağıtımı) ve iade bu id ile yapılır
    public string? PaymentTransactionId { get; set; }
}
