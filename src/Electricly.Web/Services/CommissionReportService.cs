using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class CommissionReportService(ApplicationDbContext context) : ICommissionReportService
{
    public async Task<CommissionReportData> GetReportAsync()
    {
        var deliveredItems = context.OrderItems.AsNoTracking()
            .Where(oi => oi.Order.Status == OrderStatus.Delivered);

        var totalCommission = await deliveredItems.SumAsync(oi => (decimal?)oi.CommissionAmount) ?? 0;
        var totalOrderValue = await deliveredItems.SumAsync(oi => (decimal?)(oi.UnitPrice * oi.Quantity)) ?? 0;

        var since = DateTime.UtcNow.Date.AddDays(-29);
        var dailyTotals = await deliveredItems
            .Where(oi => oi.Order.OrderDate >= since)
            .GroupBy(oi => oi.Order.OrderDate.Date)
            .Select(g => new { Date = g.Key, Amount = g.Sum(oi => oi.CommissionAmount) })
            .ToListAsync();

        var commissionLast30Days = Enumerable.Range(0, 30)
            .Select(offset => since.AddDays(offset))
            .Select(date => new DailyRevenue
            {
                Date = date,
                Amount = dailyTotals.FirstOrDefault(d => d.Date == date)?.Amount ?? 0
            })
            .ToList();

        var byCompany = await deliveredItems
            .Where(oi => oi.CompanyId != null)
            .GroupBy(oi => new { oi.CompanyId, oi.CompanyName })
            .Select(g => new CompanyCommissionSummary
            {
                CompanyId = g.Key.CompanyId!.Value,
                CompanyName = g.Key.CompanyName ?? string.Empty,
                DeliveredItemCount = g.Sum(oi => oi.Quantity),
                GrossSales = g.Sum(oi => oi.UnitPrice * oi.Quantity),
                CommissionEarned = g.Sum(oi => oi.CommissionAmount)
            })
            .OrderByDescending(c => c.CommissionEarned)
            .ToListAsync();

        return new CommissionReportData
        {
            TotalCommissionEarned = totalCommission,
            TotalDeliveredOrderValue = totalOrderValue,
            CommissionLast30Days = commissionLast30Days,
            ByCompany = byCompany
        };
    }
}
