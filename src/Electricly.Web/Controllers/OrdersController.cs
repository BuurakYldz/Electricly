using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Controllers;

[Authorize]
public class OrdersController(IOrderService orderService, IRefundService refundService, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var orders = await orderService.GetOrdersForUserAsync(userManager.GetUserId(User)!);
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await orderService.GetOrderAsync(id, userManager.GetUserId(User));
        if (order is null)
        {
            return NotFound();
        }

        ViewBag.RefundRequest = await refundService.GetActiveRequestForOrderAsync(id);
        return View(order);
    }

    public async Task<IActionResult> Confirmation(string groupNumber)
    {
        var orders = await orderService.GetOrdersByGroupNumberAsync(groupNumber, userManager.GetUserId(User));
        if (orders.Count == 0)
        {
            return NotFound();
        }

        return View(orders);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        var (success, message) = await refundService.CancelOrderAsync(
            id, userManager.GetUserId(User)!, string.IsNullOrWhiteSpace(reason) ? "Müşteri talebiyle iptal" : reason.Trim());

        TempData[success ? "Message" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestReturn(int id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "İade gerekçesi zorunludur.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var (success, message) = await refundService.RequestReturnAsync(id, userManager.GetUserId(User)!, reason.Trim());
        TempData[success ? "Message" : "Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
