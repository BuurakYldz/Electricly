using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Seller.Controllers;

public class OrdersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IOrderService orderService)
    : SellerAreaControllerBase(context, userManager)
{
    public async Task<IActionResult> Index()
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        // Satıcı yalnızca ödemesi tamamlanmış siparişleri görür
        var orders = await Context.Orders.AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.CompanyId == company!.Id && o.PaymentStatus == PaymentStatus.Paid)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var order = await Context.Orders.AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id && o.CompanyId == company!.Id && o.PaymentStatus == PaymentStatus.Paid);

        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var owns = await Context.Orders.AnyAsync(o => o.Id == id && o.CompanyId == company!.Id && o.PaymentStatus == PaymentStatus.Paid);
        if (!owns)
        {
            return NotFound();
        }

        // Teslim tarihi damgası ve iptalde stok iadesi OrderService'te tek yerde yürür
        await orderService.UpdateOrderStatusAsync(id, status);
        TempData["Message"] = "Sipariş durumu güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
