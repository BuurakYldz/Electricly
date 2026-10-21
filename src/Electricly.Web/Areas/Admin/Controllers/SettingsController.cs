using Electricly.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SettingsController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var settings = await context.PlatformSettings.FirstAsync();
        return View(settings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(decimal defaultCommissionRate)
    {
        var settings = await context.PlatformSettings.FirstAsync();
        settings.DefaultCommissionRate = defaultCommissionRate;
        settings.UpdatedAt = DateTime.UtcNow;
        await context.SaveChangesAsync();

        TempData["Message"] = "Ayarlar güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
