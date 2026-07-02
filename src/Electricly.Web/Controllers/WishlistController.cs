using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Controllers;

[Authorize]
public class WishlistController(IWishlistService wishlistService, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var products = await wishlistService.GetWishlistAsync(userManager.GetUserId(User)!);
        return View(products);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, string? returnUrl)
    {
        await wishlistService.AddAsync(userManager.GetUserId(User)!, productId);
        return LocalRedirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index", "Products")!);
    }

    // Kullanıcı giriş yapmadan favori butonuna bastığında login sonrası buraya GET ile yönlendirilir.
    [HttpGet]
    public IActionResult Add()
    {
        TempData["Message"] = "Giriş yaptınız. Lütfen ürünü tekrar favorilere ekleyin.";
        return RedirectToAction("Index", "Products");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId, string? returnUrl)
    {
        await wishlistService.RemoveAsync(userManager.GetUserId(User)!, productId);
        return LocalRedirect(!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index", "Wishlist")!);
    }
}
