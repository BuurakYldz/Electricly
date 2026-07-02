using Electricly.Web.Models;
using Electricly.Web.Services;
using Electricly.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CouponsController(ICouponService couponService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var coupons = await couponService.GetAllAsync();
        return View(coupons);
    }

    public IActionResult Create() => View(new CouponFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CouponFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await couponService.CreateAsync(new Coupon
        {
            Code = model.Code.Trim().ToUpperInvariant(),
            DiscountPercentage = model.DiscountPercentage,
            ExpiryDate = model.ExpiryDate,
            IsActive = model.IsActive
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

        return View(new CouponFormViewModel
        {
            Id = coupon.Id,
            Code = coupon.Code,
            DiscountPercentage = coupon.DiscountPercentage,
            ExpiryDate = coupon.ExpiryDate,
            IsActive = coupon.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CouponFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await couponService.UpdateAsync(id, new Coupon
        {
            Code = model.Code.Trim().ToUpperInvariant(),
            DiscountPercentage = model.DiscountPercentage,
            ExpiryDate = model.ExpiryDate,
            IsActive = model.IsActive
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
}
