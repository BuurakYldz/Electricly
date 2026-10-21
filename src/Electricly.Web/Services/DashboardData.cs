using Electricly.Web.Models;

namespace Electricly.Web.Services;

public class DashboardData
{
    public decimal TotalRevenue { get; set; }
    public int TotalOrders { get; set; }
    public decimal AverageOrderValue { get; set; }
    public int LowStockCount { get; set; }
    public List<DailyRevenue> RevenueLast30Days { get; set; } = new();
    public List<TopProduct> TopProducts { get; set; } = new();
    public Dictionary<OrderStatus, int> OrdersByStatus { get; set; } = new();
}

public class DailyRevenue
{
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
}

public class TopProduct
{
    public string ProductName { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}
