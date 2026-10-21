using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

/// <summary>
/// Müşteri ödeme sayfasını yarıda bırakırsa sipariş "ödeme bekliyor" durumunda kalır ve
/// rezerve ettiği stok kimseye satılamaz. Bu servis belirli süre ödenmeyen siparişlerin
/// rezervasyonunu serbest bırakır; sipariş silinmez, müşteri "Öde" ile tekrar deneyebilir
/// (o an stok yeniden rezerve edilir).
/// </summary>
public class AbandonedOrderCleanupService(IServiceProvider services, ILogger<AbandonedOrderCleanupService> logger)
    : BackgroundService
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan PaymentWindow = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ReleaseAbandonedReservationsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Terk edilmiş sipariş temizliği başarısız oldu.");
            }

            if (!await timer.WaitForNextTickAsync(stoppingToken))
            {
                break;
            }
        }
    }

    private async Task ReleaseAbandonedReservationsAsync(CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var stockService = scope.ServiceProvider.GetRequiredService<IStockService>();

        var cutoff = DateTime.UtcNow - PaymentWindow;
        var abandoned = await context.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .Where(o => o.PaymentStatus == PaymentStatus.Pending && !o.StockRestored && o.OrderDate < cutoff)
            .ToListAsync(cancellationToken);

        if (abandoned.Count == 0)
        {
            return;
        }

        foreach (var order in abandoned)
        {
            order.PaymentStatus = PaymentStatus.Failed;
            stockService.ReleaseReservation(order);
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("{Count} terk edilmiş siparişin stok rezervasyonu serbest bırakıldı.", abandoned.Count);
    }
}
