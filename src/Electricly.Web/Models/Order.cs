namespace Electricly.Web.Models;

public class Order
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string GroupNumber { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int? CompanyId { get; set; }
    public Company? Company { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    /// <summary>Cayma hakkı süresi bu tarihten işler (yönetmelik teslim tarihini esas alır).</summary>
    public DateTime? DeliveredAt { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    // İndirimin platform kuponundan gelen kısmı: satıcı hakedişinden düşülmez, platform karşılar
    public decimal PlatformFundedDiscount { get; set; }
    public string? CouponCode { get; set; }

    // Sipariş oluşurken stok düşülür (rezervasyon). Ödeme başarısız olur, sipariş iptal edilir
    // veya iade onaylanırsa stok ürüne geri verilir ve bu bayrak işaretlenir — çift iadeyi önler.
    public bool StockRestored { get; set; }

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
    public string? PaymentProvider { get; set; }
    public string? TransactionId { get; set; }

    public string ShippingFullName { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string ShippingCity { get; set; } = string.Empty;
    public string ShippingPostalCode { get; set; } = string.Empty;
    public string ShippingPhone { get; set; } = string.Empty;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
