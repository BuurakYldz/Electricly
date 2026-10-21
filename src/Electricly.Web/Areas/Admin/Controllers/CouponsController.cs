using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services;
using Electricly.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CouponsController(ICouponService couponService, ApplicationDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var coupons = await couponService.GetAllAsync();
        return View(coupons);
    }

    public async Task<IActionResult> Create()
    {
        var model = new CouponFormViewModel();
        await PopulateOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CouponFormViewModel model)
    {
        ValidateScope(model);
        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        await couponService.CreateAsync(new Coupon
        {
            Code = model.Code.Trim().ToUpperInvariant(),
            DiscountPercentage = model.DiscountPercentage,
            ExpiryDate = model.ExpiryDate,
            IsActive = model.IsActive,
            ProductId = model.Scope == "Product" ? model.ProductId : null,
            CategoryId = model.Scope == "Category" ? model.CategoryId : null
        });

        TempData["Message"] = "Kupon oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var coupon = await couponService.GetByIdAsync(id);
        if (coupon is null)
        {
            return NotFound();
        }

        var model = new CouponFormViewModel
        {
            Id = coupon.Id,
            Code = coupon.Code,
            DiscountPercentage = coupon.DiscountPercentage,
            ExpiryDate = coupon.ExpiryDate,
            IsActive = coupon.IsActive,
            Scope = coupon.ProductId.HasValue ? "Product" : coupon.CategoryId.HasValue ? "Category" : "All",
            ProductId = coupon.ProductId,
            CategoryId = coupon.CategoryId
        };
        await PopulateOptionsAsync(model);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CouponFormViewModel model)
    {
        ValidateScope(model);
        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        await couponService.UpdateAsync(id, new Coupon
        {
            Code = model.Code.Trim().ToUpperInvariant(),
            DiscountPercentage = model.DiscountPercentage,
            ExpiryDate = model.ExpiryDate,
            IsActive = model.IsActive,
            ProductId = model.Scope == "Product" ? model.ProductId : null,
            CategoryId = model.Scope == "Category" ? model.CategoryId : null
        });

        TempData["Message"] = "Kupon güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await couponService.DeleteAsync(id);
        TempData["Message"] = "Kupon silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidateScope(CouponFormViewModel model)
    {
        if (model.Scope == "Product" && model.ProductId is null)
        {
            ModelState.AddModelError(nameof(model.ProductId), "Lütfen bir ürün seçin.");
        }
        else if (model.Scope == "Category" && model.CategoryId is null)
        {
            ModelState.AddModelError(nameof(model.CategoryId), "Lütfen bir kategori seçin.");
        }
    }

    private async Task PopulateOptionsAsync(CouponFormViewModel model)
    {
        model.ProductOptions = await context.Products.AsNoTracking().OrderBy(p => p.Name)
            .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Name })
            .ToListAsync();
        model.CategoryOptions = await context.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();
    }
}
