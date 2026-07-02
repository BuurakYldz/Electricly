using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Controllers;

[Authorize]
public class OrdersController(IOrderService orderService, UserManager<ApplicationUser> userManager) : Controller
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

        return View(order);
    }

    public async Task<IActionResult> Confirmation(int id)
    {
        var order = await orderService.GetOrderAsync(id, userManager.GetUserId(User));
        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }
}
