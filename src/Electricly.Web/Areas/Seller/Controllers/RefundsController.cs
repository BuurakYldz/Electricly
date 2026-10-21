using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Areas.Seller.Controllers;

public class RefundsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IRefundService refundService)
    : SellerAreaControllerBase(context, userManager)
{
    public async Task<IActionResult> Index()
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var requests = await refundService.GetRequestsAsync(company!.Id);
        return View(requests);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, string? note)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var (success, message) = await refundService.ApproveAsync(id, company!.Id, note);
        TempData[success ? "Message" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? note)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var (success, message) = await refundService.RejectAsync(id, company!.Id, note);
        TempData[success ? "Message" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }
}
