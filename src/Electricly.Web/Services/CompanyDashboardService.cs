using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class CompanyDashboardService(ApplicationDbContext context) : ICompanyDashboardService
{
    public async Task<CompanyDashboardData> GetDashboardDataAsync(int companyId)
    {
        var revenueItems = context.OrderItems.AsNoTracking()
            .Where(oi => oi.CompanyId == companyId && oi.Order.Status != OrderStatus.Cancelled);

        var totalRevenue = await revenueItems.SumAsync(oi => (decimal?)(oi.UnitPrice * oi.Quantity)) ?? 0;
        var totalOrders = await revenueItems.Select(oi => oi.OrderId).Distinct().CountAsync();

        var since = DateTime.UtcNow.Date.AddDays(-29);
        var dailyTotals = await revenueItems
            .Where(oi => oi.Order.OrderDate >= since)
            .GroupBy(oi => oi.Order.OrderDate.Date)
            .Select(g => new { Date = g.Key, Amount = g.Sum(oi => oi.UnitPrice * oi.Quantity) })
            .ToListAsync();

        var revenueLast30Days = Enumerable.Range(0, 30)
            .Select(offset => since.AddDays(offset))
            .Select(date => new DailyRevenue
            {
                Date = date,
                Amount = dailyTotals.FirstOrDefault(d => d.Date == date)?.Amount ?? 0
            })
            .ToList();

        return new CompanyDashboardData
        {
            TotalRevenue = totalRevenue,
            TotalOrders = totalOrders,
            ProductCount = await context.Products.CountAsync(p => p.CompanyId == companyId),
            LowStockCount = await context.Products.CountAsync(p => p.CompanyId == companyId && p.IsActive && p.StockQuantity <= p.LowStockThreshold),
            RevenueLast30Days = revenueLast30Days
        };
    }
}
