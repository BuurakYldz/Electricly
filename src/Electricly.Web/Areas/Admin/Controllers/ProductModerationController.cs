using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ProductModerationController(ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var pending = await context.Products.AsNoTracking()
            .Include(p => p.Category).Include(p => p.Company)
            .Where(p => p.ApprovalStatus == ProductApprovalStatus.Pending)
            .OrderBy(p => p.CreatedAt)
            .ToListAsync();

        return View(pending);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var product = await context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        product.ApprovalStatus = ProductApprovalStatus.Approved;
        product.ModerationNote = null;
        await context.SaveChangesAsync();

        TempData["Message"] = $"'{product.Name}' onaylandı ve satışa açıldı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? note)
    {
        var product = await context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        product.ApprovalStatus = ProductApprovalStatus.Rejected;
        product.ModerationNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        await context.SaveChangesAsync();

        TempData["Message"] = $"'{product.Name}' reddedildi.";
        return RedirectToAction(nameof(Index));
    }
}
