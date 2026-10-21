using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.ViewModels.Company;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Controllers;

[Authorize]
[Route("firma-basvurusu")]
public class CompanyRegistrationController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var userId = userManager.GetUserId(User)!;
        var isMember = await context.CompanyMembers.AsNoTracking().AnyAsync(m => m.UserId == userId);
        if (isMember)
        {
            return RedirectToAction(nameof(Status));
        }

        return View(new CompanyApplicationViewModel());
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Apply(CompanyApplicationViewModel model)
    {
        var userId = userManager.GetUserId(User)!;
        if (await context.CompanyMembers.AnyAsync(m => m.UserId == userId))
        {
            return RedirectToAction(nameof(Status));
        }

        if (await context.Companies.AnyAsync(c => c.Slug == model.Slug))
        {
            ModelState.AddModelError(nameof(model.Slug), "Bu slug zaten kullanılıyor.");
        }

        if (!ModelState.IsValid)
        {
            return View(nameof(Index), model);
        }

        var company = new Company
        {
            Name = model.Name,
            Slug = model.Slug,
            TaxNumber = model.TaxNumber,
            TaxOffice = model.TaxOffice,
            ContactPhone = model.ContactPhone,
            ContactEmail = model.ContactEmail,
            Iban = model.Iban.Replace(" ", "").ToUpperInvariant(),
            Address = model.Address,
            Description = model.Description,
            LogoUrl = model.LogoUrl,
            OwnerUserId = userId
        };
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        context.CompanyMembers.Add(new CompanyMember
        {
            CompanyId = company.Id,
            UserId = userId,
            Role = CompanyMemberRole.Owner
        });
        await context.SaveChangesAsync();

        var user = await userManager.GetUserAsync(User);
        await userManager.AddToRoleAsync(user!, "Company");
        await signInManager.RefreshSignInAsync(user!);

        TempData["Message"] = "Firma başvurunuz alındı, onay bekleniyor.";
        return RedirectToAction(nameof(Status));
    }

    [HttpGet("durum")]
    public async Task<IActionResult> Status()
    {
        var userId = userManager.GetUserId(User)!;
        var company = await context.CompanyMembers.AsNoTracking()
            .Where(m => m.UserId == userId)
            .Select(m => m.Company)
            .FirstOrDefaultAsync();
        if (company is null)
        {
            return RedirectToAction(nameof(Index));
        }

        if (company.Status == CompanyStatus.Approved)
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Seller" });
        }

        return View(company);
    }
}
