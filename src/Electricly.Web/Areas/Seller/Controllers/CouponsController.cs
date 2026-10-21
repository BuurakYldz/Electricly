using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.ViewModels.Company;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Seller.Controllers;

public class CouponsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    : SellerAreaControllerBase(context, userManager)
{
    public async Task<IActionResult> Index()
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var coupons = await Context.Coupons.AsNoTracking().Include(c => c.Product)
            .Where(c => c.CompanyId == company!.Id)
            .OrderByDescending(c => c.Id)
            .ToListAsync();

        return View(coupons);
    }

    public async Task<IActionResult> Create()
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        return View(new SellerCouponFormViewModel { ProductOptions = await GetProductOptionsAsync(company!.Id) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SellerCouponFormViewModel model)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var code = model.Code.Trim().ToUpperInvariant();
        if (await Context.Coupons.AnyAsync(c => c.Code == code))
        {
            ModelState.AddModelError(nameof(model.Code), "Bu kupon kodu zaten kullanılıyor.");
        }

        if (model.ProductId.HasValue &&
            !await Context.Products.AnyAsync(p => p.Id == model.ProductId.Value && p.CompanyId == company!.Id))
        {
            ModelState.AddModelError(nameof(model.ProductId), "Yalnızca kendi ürünlerinizi kapsam olarak seçebilirsiniz.");
        }

        if (!ModelState.IsValid)
        {
            model.ProductOptions = await GetProductOptionsAsync(company!.Id);
            return View(model);
        }

        Context.Coupons.Add(new Coupon
        {
            Code = code,
            DiscountPercentage = model.DiscountPercentage,
            ExpiryDate = model.ExpiryDate?.ToUniversalTime(),
            IsActive = model.IsActive,
            ProductId = model.ProductId,
            CompanyId = company!.Id
        });
        await Context.SaveChangesAsync();

        TempData["Message"] = "Kupon oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var coupon = await Context.Coupons.FirstOrDefaultAsync(c => c.Id == id && c.CompanyId == company!.Id);
        if (coupon is null)
        {
            return NotFound();
        }

        coupon.IsActive = !coupon.IsActive;
        await Context.SaveChangesAsync();

        TempData["Message"] = coupon.IsActive ? "Kupon aktifleştirildi." : "Kupon pasifleştirildi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var coupon = await Context.Coupons.FirstOrDefaultAsync(c => c.Id == id && c.CompanyId == company!.Id);
        if (coupon is null)
        {
            return NotFound();
        }

        Context.Coupons.Remove(coupon);
        await Context.SaveChangesAsync();

        TempData["Message"] = "Kupon silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> GetProductOptionsAsync(int companyId) =>
        await Context.Products.AsNoTracking()
            .Where(p => p.CompanyId == companyId)
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Name })
            .ToListAsync();
}
