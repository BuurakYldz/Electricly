using Electricly.Web.Models;

namespace Electricly.Web.Services;

public class CompanyPayoutSummary
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int DeliveredOrderCount { get; set; }
    public decimal TotalEarned { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal Outstanding => TotalEarned - TotalPaid;
}

public class PayoutOrderLine
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PlatformFundedDiscount { get; set; }
    public decimal Commission { get; set; }
    public decimal Payable => TotalAmount + PlatformFundedDiscount - Commission;
}

public class CompanyPayoutStatement
{
    public Company Company { get; set; } = null!;
    public List<PayoutOrderLine> Orders { get; set; } = new();
    public List<Payout> Payouts { get; set; } = new();
    public decimal TotalEarned { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal Outstanding => TotalEarned - TotalPaid;
}
