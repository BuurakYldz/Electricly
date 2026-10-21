using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services.Payments;
using Electricly.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CompaniesController(ApplicationDbContext context, IPaymentGateway paymentGateway) : Controller
{
    public async Task<IActionResult> Index()
    {
        var companies = await context.Companies.AsNoTracking().Include(c => c.OwnerUser)
            .OrderBy(c => c.Status == CompanyStatus.Pending ? 0 : 1)
            .ThenByDescending(c => c.CreatedAt)
            .ToListAsync();
        return View(companies);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var company = await context.Companies.FindAsync(id);
        if (company is null)
        {
            return NotFound();
        }

        company.Status = CompanyStatus.Approved;
        company.ApprovedAt = DateTime.UtcNow;
        company.RejectionReason = null;
        await context.SaveChangesAsync();

        // Onaylanan firma ödeme kuruluşuna alt üye işyeri olarak kaydedilir;
        // başarısız olursa onay bozulmaz, Düzenle sayfasından tekrar denenebilir.
        var registration = await paymentGateway.RegisterSubMerchantAsync(company);
        if (registration.Success)
        {
            company.SubMerchantKey = registration.SubMerchantKey;
            await context.SaveChangesAsync();
            TempData["Message"] = "Firma onaylandı ve ödeme kuruluşu kaydı oluşturuldu.";
        }
        else
        {
            TempData["Error"] = $"Firma onaylandı ancak ödeme kuruluşu kaydı yapılamadı: {registration.ErrorMessage} Düzenle sayfasından tekrar deneyebilirsiniz.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterSubMerchant(int id)
    {
        var company = await context.Companies.FindAsync(id);
        if (company is null)
        {
            return NotFound();
        }

        var registration = await paymentGateway.RegisterSubMerchantAsync(company);
        if (registration.Success)
        {
            company.SubMerchantKey = registration.SubMerchantKey;
            await context.SaveChangesAsync();
            TempData["Message"] = "Ödeme kuruluşu kaydı oluşturuldu.";
        }
        else
        {
            TempData["Error"] = registration.ErrorMessage;
        }

        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string reason)
    {
        var company = await context.Companies.FindAsync(id);
        if (company is null)
        {
            return NotFound();
        }

        company.Status = CompanyStatus.Rejected;
        company.RejectionReason = reason;
        await context.SaveChangesAsync();

        TempData["Message"] = "Firma reddedildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Suspend(int id)
    {
        var company = await context.Companies.FindAsync(id);
        if (company is null)
        {
            return NotFound();
        }

        company.Status = CompanyStatus.Suspended;

        var products = await context.Products.Where(p => p.CompanyId == id).ToListAsync();
        foreach (var product in products)
        {
            product.IsActive = false;
        }

        await context.SaveChangesAsync();

        TempData["Message"] = "Firma askıya alındı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(int id)
    {
        var company = await context.Companies.FindAsync(id);
        if (company is null)
        {
            return NotFound();
        }

        company.Status = CompanyStatus.Approved;
        await context.SaveChangesAsync();

        TempData["Message"] = "Firma tekrar aktifleştirildi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var company = await context.Companies.FindAsync(id);
        if (company is null)
        {
            return NotFound();
        }

        return View(new CompanyFormViewModel
        {
            Id = company.Id,
            Name = company.Name,
            TaxNumber = company.TaxNumber,
            ContactEmail = company.ContactEmail,
            ContactPhone = company.ContactPhone,
            Status = company.Status,
            CommissionRateOverride = company.CommissionRateOverride,
            Iban = company.Iban,
            SubMerchantKey = company.SubMerchantKey
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CompanyFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var company = await context.Companies.FindAsync(id);
        if (company is null)
        {
            return NotFound();
        }

        company.CommissionRateOverride = model.CommissionRateOverride;
        company.Iban = string.IsNullOrWhiteSpace(model.Iban) ? null : model.Iban.Replace(" ", "").ToUpperInvariant();
        await context.SaveChangesAsync();

        TempData["Message"] = "Firma güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
