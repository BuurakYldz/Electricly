using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PayoutsController(IPayoutService payoutService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var summary = await payoutService.GetAdminSummaryAsync();
        return View(summary);
    }

    public async Task<IActionResult> Details(int id)
    {
        var statement = await payoutService.GetCompanyStatementAsync(id);
        if (statement is null)
        {
            return NotFound();
        }

        return View(statement);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPayment(int id, decimal amount, string? note)
    {
        try
        {
            await payoutService.RecordPayoutAsync(id, amount, note);
            TempData["Message"] = $"{amount.ToString("N2")} ₺ ödeme kaydedildi.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
