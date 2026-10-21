using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class OrderService(ApplicationDbContext context, ICouponService couponService, IStockService stockService) : IOrderService
{
    public async Task<List<Order>> CreateOrderFromCartAsync(string userId, ShippingInfo shippingInfo)
    {
        var cart = await context.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Company)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null || cart.Items.Count == 0)
        {
            throw new InvalidOperationException("Sepetiniz boş.");
        }

        foreach (var item in cart.Items)
        {
            if (item.Quantity > item.Product.StockQuantity)
            {
                throw new InvalidOperationException($"'{item.Product.Name}' için yeterli stok yok.");
            }
        }

        CouponApplicationResult? couponResult = null;
        if (cart.CouponCode is not null)
        {
            var evaluated = await couponService.EvaluateAsync(cart.CouponCode, cart.Items);
            couponResult = evaluated.Success ? evaluated : null;
        }

        var defaultCommissionRate = await context.PlatformSettings.AsNoTracking()
            .Select(s => s.DefaultCommissionRate).FirstOrDefaultAsync();

        await using var transaction = await context.Database.BeginTransactionAsync();

        // Split the cart into one sub-order per company (null = platform's own products) so each
        // seller only sees/manages their own order and its status independently of siblings.
        var groups = cart.Items
            .GroupBy(i => i.Product.CompanyId)
            .OrderBy(g => g.Key ?? int.MinValue)
            .ToList();

        var groupNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}";
        var totalDiscount = couponResult?.DiscountAmount ?? 0;
        var couponCompanyId = couponResult?.Coupon?.CompanyId;
        var cartSubtotal = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
        var remainingDiscount = totalDiscount;

        var orders = new List<Order>();

        for (var i = 0; i < groups.Count; i++)
        {
            var group = groups[i];
            var isLast = i == groups.Count - 1;
            var companyId = group.Key;
            var company = group.First().Product.Company;

            var order = new Order
            {
                OrderNumber = groups.Count == 1 ? groupNumber : $"{groupNumber}-{i + 1}",
                GroupNumber = groupNumber,
                UserId = userId,
                CompanyId = companyId,
                Status = OrderStatus.Pending,
                ShippingFullName = shippingInfo.FullName,
                ShippingAddress = shippingInfo.Address,
                ShippingCity = shippingInfo.City,
                ShippingPostalCode = shippingInfo.PostalCode,
                ShippingPhone = shippingInfo.Phone
            };

            foreach (var item in group)
            {
                var commissionRate = company is null ? 0m : company.CommissionRateOverride ?? defaultCommissionRate;
                var commissionAmount = Math.Round(item.UnitPrice * item.Quantity * commissionRate / 100m, 2);

                order.Items.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    ProductName = item.Product.Name,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity,
                    CompanyId = companyId,
                    CompanyName = company?.Name,
                    CommissionRate = commissionRate,
                    CommissionAmount = commissionAmount
                });

                item.Product.StockQuantity -= item.Quantity;
            }

            var groupSubtotal = order.Items.Sum(oi => oi.UnitPrice * oi.Quantity);

            // Firma kuponunun indirimi tamamen o firmanın alt-siparişine yazılır;
            // platform kuponları alt-siparişlere ciro oranında dağıtılır
            decimal groupDiscount;
            if (couponCompanyId is not null)
            {
                groupDiscount = companyId == couponCompanyId ? totalDiscount : 0m;
            }
            else
            {
                groupDiscount = isLast
                    ? remainingDiscount
                    : Math.Round(totalDiscount * groupSubtotal / cartSubtotal, 2);
            }

            remainingDiscount -= groupDiscount;

            order.CouponCode = groupDiscount > 0 ? couponResult?.Coupon?.Code : null;
            order.DiscountAmount = groupDiscount;
            // Platform kuponunun indirimi platform tarafından karşılanır — satıcı hakedişinden düşülmez
            order.PlatformFundedDiscount = couponCompanyId is null ? groupDiscount : 0m;
            order.TotalAmount = groupSubtotal - groupDiscount;

            context.Orders.Add(order);
            orders.Add(order);
        }

        context.CartItems.RemoveRange(cart.Items);
        cart.CouponCode = null;
        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return orders;
    }

    public Task<List<Order>> GetOrdersForUserAsync(string userId) =>
        context.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Company)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public Task<Order?> GetOrderAsync(int orderId, string? userId)
    {
        var query = context.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Company).Where(o => o.Id == orderId);
        if (userId is not null)
        {
            query = query.Where(o => o.UserId == userId);
        }

        return query.FirstOrDefaultAsync();
    }

    public Task<List<Order>> GetOrdersByGroupNumberAsync(string groupNumber, string? userId)
    {
        var query = context.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Company)
            .Where(o => o.GroupNumber == groupNumber);
        if (userId is not null)
        {
            query = query.Where(o => o.UserId == userId);
        }

        return query.OrderBy(o => o.Id).ToListAsync();
    }

    public Task<List<Order>> GetAllOrdersAsync() =>
        context.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.User).Include(o => o.Company)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public async Task UpdateOrderStatusAsync(int orderId, OrderStatus status)
    {
        var order = await context.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null)
        {
            return;
        }

        order.Status = status;

        // Cayma hakkı süresi teslim tarihinden işlediği için teslimat anı kaydedilir
        if (status == OrderStatus.Delivered && order.DeliveredAt is null)
        {
            order.DeliveredAt = DateTime.UtcNow;
        }

        // İptal edilen siparişin rezerve ettiği stok satışa geri döner
        if (status is OrderStatus.Cancelled or OrderStatus.Returned)
        {
            stockService.ReleaseReservation(order);
        }

        await context.SaveChangesAsync();
    }

    public Task<List<Order>> GetUnpaidOrdersByGroupAsync(string groupNumber, string userId) =>
        context.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Company)
            .Where(o => o.GroupNumber == groupNumber && o.UserId == userId
                && o.PaymentStatus != PaymentStatus.Paid && o.Status != OrderStatus.Cancelled)
            .OrderBy(o => o.Id)
            .ToListAsync();

    public async Task MarkGroupPaidAsync(string groupNumber, string provider, string transactionId, Dictionary<int, string>? itemTransactionIds = null)
    {
        var orders = await context.Orders.Include(o => o.Items)
            .Where(o => o.GroupNumber == groupNumber && o.PaymentStatus != PaymentStatus.Paid)
            .ToListAsync();

        foreach (var order in orders)
        {
            order.PaymentStatus = PaymentStatus.Paid;
            order.PaymentProvider = provider;
            order.TransactionId = transactionId;

            if (itemTransactionIds is not null)
            {
                foreach (var item in order.Items)
                {
                    if (itemTransactionIds.TryGetValue(item.Id, out var txnId))
                    {
                        item.PaymentTransactionId = txnId;
                    }
                }
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task MarkGroupPaymentFailedAsync(string groupNumber)
    {
        var orders = await context.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .Where(o => o.GroupNumber == groupNumber && o.PaymentStatus == PaymentStatus.Pending)
            .ToListAsync();

        foreach (var order in orders)
        {
            order.PaymentStatus = PaymentStatus.Failed;
            // Ödeme alınamadı; rezerve edilen stok başkalarına açılır.
            // Müşteri tekrar denerse ödeme adımında yeniden rezerve edilir.
            stockService.ReleaseReservation(order);
        }

        await context.SaveChangesAsync();
    }

    public async Task<(bool Success, string? ErrorMessage)> TryReserveStockForPaymentAsync(string groupNumber, string userId)
    {
        var orders = await context.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .Where(o => o.GroupNumber == groupNumber && o.UserId == userId
                && o.PaymentStatus != PaymentStatus.Paid && o.Status != OrderStatus.Cancelled)
            .ToListAsync();

        foreach (var order in orders)
        {
            var (success, error) = stockService.TryReserveAgain(order);
            if (!success)
            {
                return (false, error);
            }
        }

        await context.SaveChangesAsync();
        return (true, null);
    }
}
