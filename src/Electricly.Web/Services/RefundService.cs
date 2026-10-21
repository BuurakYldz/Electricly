using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services.Payments;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class RefundService(ApplicationDbContext context, IPaymentGateway paymentGateway, IStockService stockService)
    : IRefundService
{
    public async Task<(bool Success, string Message)> CancelOrderAsync(int orderId, string userId, string reason)
    {
        var order = await LoadOrderAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null)
        {
            return (false, "Sipariş bulunamadı.");
        }

        if (!RefundPolicy.CanCancel(order))
        {
            return (false, "Bu sipariş artık iptal edilemez. Kargoya verilmiş siparişler için iade talebi oluşturabilirsiniz.");
        }

        // Ödeme alınmışsa para iadesi yapılır; ödenmemiş siparişte yalnızca rezervasyon serbest bırakılır
        var refundedAmount = 0m;
        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            var refund = await paymentGateway.RefundOrderAsync(order, reason);
            if (!refund.Success)
            {
                return (false, refund.ErrorMessage ?? "Para iadesi yapılamadı.");
            }

            refundedAmount = refund.RefundedAmount;
            order.PaymentStatus = PaymentStatus.Refunded;
        }

        order.Status = OrderStatus.Cancelled;
        stockService.ReleaseReservation(order);

        context.RefundRequests.Add(new RefundRequest
        {
            OrderId = order.Id,
            UserId = userId,
            Type = RefundRequestType.Cancellation,
            Status = RefundRequestStatus.Approved,
            Reason = reason,
            RefundedAmount = refundedAmount,
            ResolvedAt = DateTime.UtcNow,
            ResolutionNote = "Kargoya verilmeden iptal edildi."
        });

        await context.SaveChangesAsync();

        return (true, refundedAmount > 0
            ? $"Siparişiniz iptal edildi. {refundedAmount:N2} ₺ tutarındaki ödemeniz iade edildi; bankanıza yansıması birkaç iş günü sürebilir."
            : "Siparişiniz iptal edildi.");
    }

    public async Task<(bool Success, string Message)> RequestReturnAsync(int orderId, string userId, string reason)
    {
        var order = await LoadOrderAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null)
        {
            return (false, "Sipariş bulunamadı.");
        }

        if (!RefundPolicy.CanRequestReturn(order, DateTime.UtcNow))
        {
            return (false, $"İade talebi yalnızca teslim edilmiş siparişler için ve teslimattan sonraki {RefundPolicy.ReturnWindowDays} gün içinde oluşturulabilir.");
        }

        if (await context.RefundRequests.AnyAsync(r => r.OrderId == orderId && r.Status == RefundRequestStatus.Pending))
        {
            return (false, "Bu sipariş için zaten bekleyen bir iade talebiniz var.");
        }

        context.RefundRequests.Add(new RefundRequest
        {
            OrderId = order.Id,
            UserId = userId,
            Type = RefundRequestType.Return,
            Status = RefundRequestStatus.Pending,
            Reason = reason
        });
        await context.SaveChangesAsync();

        return (true, "İade talebiniz satıcıya iletildi. Sonucu Siparişlerim sayfasından takip edebilirsiniz.");
    }

    public async Task<(bool Success, string Message)> ApproveAsync(int refundRequestId, int? companyId, string? note)
    {
        var request = await context.RefundRequests
            .Include(r => r.Order).ThenInclude(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(r => r.Id == refundRequestId);

        if (request is null || (companyId is not null && request.Order.CompanyId != companyId))
        {
            return (false, "İade talebi bulunamadı.");
        }

        if (request.Status != RefundRequestStatus.Pending)
        {
            return (false, "Bu talep zaten sonuçlandırılmış.");
        }

        var order = request.Order;
        var refundedAmount = 0m;
        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            var refund = await paymentGateway.RefundOrderAsync(order, request.Reason);
            if (!refund.Success)
            {
                return (false, refund.ErrorMessage ?? "Para iadesi yapılamadı.");
            }

            refundedAmount = refund.RefundedAmount;
            order.PaymentStatus = PaymentStatus.Refunded;
        }

        // Sipariş "İade Edildi" olunca hakediş hesabından da otomatik düşer:
        // PayoutService yalnızca Delivered + Paid siparişleri sayar.
        order.Status = OrderStatus.Returned;
        stockService.ReleaseReservation(order);

        request.Status = RefundRequestStatus.Approved;
        request.RefundedAmount = refundedAmount;
        request.ResolutionNote = note;
        request.ResolvedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();
        return (true, $"İade onaylandı. {refundedAmount:N2} ₺ müşteriye iade edildi ve ürünler stoğa geri eklendi.");
    }

    public async Task<(bool Success, string Message)> RejectAsync(int refundRequestId, int? companyId, string? note)
    {
        var request = await context.RefundRequests.Include(r => r.Order)
            .FirstOrDefaultAsync(r => r.Id == refundRequestId);

        if (request is null || (companyId is not null && request.Order.CompanyId != companyId))
        {
            return (false, "İade talebi bulunamadı.");
        }

        if (request.Status != RefundRequestStatus.Pending)
        {
            return (false, "Bu talep zaten sonuçlandırılmış.");
        }

        request.Status = RefundRequestStatus.Rejected;
        request.ResolutionNote = note;
        request.ResolvedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        return (true, "İade talebi reddedildi.");
    }

    public Task<List<RefundRequest>> GetRequestsAsync(int? companyId, bool pendingOnly = false)
    {
        var query = context.RefundRequests.AsNoTracking()
            .Include(r => r.Order).ThenInclude(o => o.Items)
            .Include(r => r.Order).ThenInclude(o => o.Company)
            .Include(r => r.User)
            .AsQueryable();

        if (companyId is not null)
        {
            query = query.Where(r => r.Order.CompanyId == companyId);
        }

        if (pendingOnly)
        {
            query = query.Where(r => r.Status == RefundRequestStatus.Pending);
        }

        return query
            .OrderBy(r => r.Status == RefundRequestStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.RequestedAt)
            .ToListAsync();
    }

    public Task<RefundRequest?> GetActiveRequestForOrderAsync(int orderId) =>
        context.RefundRequests.AsNoTracking()
            .Where(r => r.OrderId == orderId)
            .OrderByDescending(r => r.RequestedAt)
            .FirstOrDefaultAsync();

    private Task<Order?> LoadOrderAsync(System.Linq.Expressions.Expression<Func<Order, bool>> predicate) =>
        context.Orders.Include(o => o.Items).ThenInclude(i => i.Product).FirstOrDefaultAsync(predicate);
}
