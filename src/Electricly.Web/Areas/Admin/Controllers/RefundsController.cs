using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class RefundsController(IRefundService refundService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var requests = await refundService.GetRequestsAsync(companyId: null);
        return View(requests);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? note)
    {
        var (success, message) = await refundService.ApproveAsync(id, companyId: null, note);
        TempData[success ? "Message" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? note)
    {
        var (success, message) = await refundService.RejectAsync(id, companyId: null, note);
        TempData[success ? "Message" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}
