using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class OrdersController(IOrderService orderService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var orders = await orderService.GetAllOrdersAsync();
        return View(orders);
    }

    public async Task<IActionResult> Details(int id)
    {
        var order = await orderService.GetOrderAsync(id, userId: null);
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
        await orderService.UpdateOrderStatusAsync(id, status);
        TempData["Message"] = "Sipariş durumu güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
