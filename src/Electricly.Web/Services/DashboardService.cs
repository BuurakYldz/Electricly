using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class DashboardService(ApplicationDbContext context, IProductService productService) : IDashboardService
{
    public async Task<DashboardData> GetDashboardDataAsync()
    {
        var revenueOrders = context.Orders.AsNoTracking().Where(o => o.Status != OrderStatus.Cancelled);

        var totalRevenue = await revenueOrders.SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
        var totalOrders = await revenueOrders.CountAsync();

        var since = DateTime.UtcNow.Date.AddDays(-29);
        var dailyTotals = await revenueOrders
            .Where(o => o.OrderDate >= since)
            .GroupBy(o => o.OrderDate.Date)
            .Select(g => new { Date = g.Key, Amount = g.Sum(o => o.TotalAmount) })
            .ToListAsync();

        var revenueLast30Days = Enumerable.Range(0, 30)
            .Select(offset => since.AddDays(offset))
            .Select(date => new DailyRevenue
            {
                Date = date,
                Amount = dailyTotals.FirstOrDefault(d => d.Date == date)?.Amount ?? 0
            })
            .ToList();

        var topProducts = await context.OrderItems.AsNoTracking()
            .Where(oi => oi.Order.Status != OrderStatus.Cancelled)
            .GroupBy(oi => oi.ProductName)
            .Select(g => new TopProduct
            {
                ProductName = g.Key,
                QuantitySold = g.Sum(oi => oi.Quantity),
                Revenue = g.Sum(oi => oi.UnitPrice * oi.Quantity)
            })
            .OrderByDescending(p => p.Revenue)
            .Take(5)
            .ToListAsync();

        var ordersByStatus = await context.Orders.AsNoTracking()
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Status, g => g.Count);

        return new DashboardData
        {
            TotalRevenue = totalRevenue,
            TotalOrders = totalOrders,
            AverageOrderValue = totalOrders == 0 ? 0 : totalRevenue / totalOrders,
            LowStockCount = await productService.GetLowStockCountAsync(),
            RevenueLast30Days = revenueLast30Days,
            TopProducts = topProducts,
            OrdersByStatus = ordersByStatus
        };
    }
}
