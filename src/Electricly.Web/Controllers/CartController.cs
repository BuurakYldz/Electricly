using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Controllers;

[Authorize]
public class CartController(ICartService cartService, ICouponService couponService, UserManager<Models.ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var cart = await cartService.GetOrCreateCartAsync(userManager.GetUserId(User)!);
        var coupon = cart.CouponCode is null ? null : await couponService.ValidateAsync(cart.CouponCode);
        return View(new ViewModels.CartViewModel { Cart = cart, AppliedCoupon = coupon });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        await cartService.AddToCartAsync(userManager.GetUserId(User)!, productId, quantity);
        TempData["Message"] = "Ürün sepete eklendi.";
        return RedirectToAction("Index", "Cart");
    }

    // Kullanıcı giriş yapmadan "Sepete Ekle"ye bastığında login sonrası buraya GET ile yönlendirilir
    // (orijinal istek POST body'sinde productId taşıdığından burada tekrar eklenemez).
    [HttpGet]
    public IActionResult Add()
    {
        TempData["Message"] = "Giriş yaptınız. Lütfen ürünü tekrar sepete ekleyin.";
        return RedirectToAction("Index", "Products");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
    {
        await cartService.UpdateQuantityAsync(userManager.GetUserId(User)!, cartItemId, quantity);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId)
    {
        await cartService.RemoveFromCartAsync(userManager.GetUserId(User)!, cartItemId);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon(string couponCode)
    {
        var userId = userManager.GetUserId(User)!;
        var coupon = await couponService.ValidateAsync(couponCode.Trim().ToUpperInvariant());

        if (coupon is null)
        {
            TempData["Error"] = "Kupon kodu geçersiz veya süresi dolmuş.";
        }
        else
        {
            await cartService.SetCouponAsync(userId, coupon.Code);
            TempData["Message"] = $"'{coupon.Code}' kuponu uygulandı: %{coupon.DiscountPercentage:0.##} indirim.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCoupon()
    {
        await cartService.SetCouponAsync(userManager.GetUserId(User)!, null);
        return RedirectToAction(nameof(Index));
    }
}
