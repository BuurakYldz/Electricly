using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class PayoutService(ApplicationDbContext context) : IPayoutService
{
    // Hakediş = müşterinin ödediği tutar + platformun karşıladığı kupon indirimi - platform komisyonu.
    // Yalnızca ödemesi alınmış VE teslim edilmiş siparişler hakedişe girer.
    public async Task<List<CompanyPayoutSummary>> GetAdminSummaryAsync()
    {
        var earnings = await context.Orders.AsNoTracking()
            .Where(o => o.CompanyId != null && o.Status == OrderStatus.Delivered && o.PaymentStatus == PaymentStatus.Paid)
            .GroupBy(o => o.CompanyId!.Value)
            .Select(g => new
            {
                CompanyId = g.Key,
                DeliveredOrderCount = g.Count(),
                Earned = g.Sum(o => o.TotalAmount + o.PlatformFundedDiscount - o.Items.Sum(i => i.CommissionAmount))
            })
            .ToListAsync();

        var paid = await context.Payouts.AsNoTracking()
            .GroupBy(p => p.CompanyId)
            .Select(g => new { CompanyId = g.Key, Paid = g.Sum(p => p.Amount) })
            .ToListAsync();

        var companies = await context.Companies.AsNoTracking()
            .Where(c => c.Status == CompanyStatus.Approved)
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync();

        return companies.Select(c =>
        {
            var earning = earnings.FirstOrDefault(e => e.CompanyId == c.Id);
            return new CompanyPayoutSummary
            {
                CompanyId = c.Id,
                CompanyName = c.Name,
                DeliveredOrderCount = earning?.DeliveredOrderCount ?? 0,
                TotalEarned = earning?.Earned ?? 0,
                TotalPaid = paid.FirstOrDefault(p => p.CompanyId == c.Id)?.Paid ?? 0
            };
        })
        .OrderByDescending(s => s.Outstanding)
        .ToList();
    }

    public async Task<CompanyPayoutStatement?> GetCompanyStatementAsync(int companyId)
    {
        var company = await context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == companyId);
        if (company is null)
        {
            return null;
        }

        var orders = await context.Orders.AsNoTracking()
            .Where(o => o.CompanyId == companyId && o.Status == OrderStatus.Delivered && o.PaymentStatus == PaymentStatus.Paid)
            .OrderByDescending(o => o.OrderDate)
            .Select(o => new PayoutOrderLine
            {
                OrderId = o.Id,
                OrderNumber = o.OrderNumber,
                OrderDate = o.OrderDate,
                TotalAmount = o.TotalAmount,
                PlatformFundedDiscount = o.PlatformFundedDiscount,
                Commission = o.Items.Sum(i => i.CommissionAmount)
            })
            .ToListAsync();

        var payouts = await context.Payouts.AsNoTracking()
            .Where(p => p.CompanyId == companyId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return new CompanyPayoutStatement
        {
            Company = company,
            Orders = orders,
            Payouts = payouts,
            TotalEarned = orders.Sum(o => o.Payable),
            TotalPaid = payouts.Sum(p => p.Amount)
        };
    }

    public async Task RecordPayoutAsync(int companyId, decimal amount, string? note)
    {
        if (amount <= 0)
        {
            throw new InvalidOperationException("Ödeme tutarı sıfırdan büyük olmalıdır.");
        }

        var statement = await GetCompanyStatementAsync(companyId)
            ?? throw new InvalidOperationException("Firma bulunamadı.");

        if (amount > statement.Outstanding)
        {
            throw new InvalidOperationException(
                $"Ödeme tutarı kalan bakiyeyi ({statement.Outstanding.ToString("N2")} ₺) aşamaz.");
        }

        context.Payouts.Add(new Payout
        {
            CompanyId = companyId,
            Amount = amount,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        });
        await context.SaveChangesAsync();
    }
}
