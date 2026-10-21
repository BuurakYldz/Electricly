namespace Electricly.Web.Services;

public class CompanyDashboardData
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public int ProductCount { get; set; }
    public int LowStockCount { get; set; }
    public List<DailyRevenue> RevenueLast30Days { get; set; } = new();
}
