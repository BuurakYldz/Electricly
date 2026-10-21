namespace Electricly.Web.Services;

public class CommissionReportData
{
    public decimal TotalCommissionEarned { get; set; }
    public decimal TotalDeliveredOrderValue { get; set; }
    public List<DailyRevenue> CommissionLast30Days { get; set; } = new();
    public List<CompanyCommissionSummary> ByCompany { get; set; } = new();
}

public class CompanyCommissionSummary
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int DeliveredItemCount { get; set; }
    public decimal GrossSales { get; set; }
    public decimal CommissionEarned { get; set; }
}
