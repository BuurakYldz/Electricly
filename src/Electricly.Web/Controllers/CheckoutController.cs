using Electricly.Web.Models;
using Electricly.Web.Services;
using Electricly.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Controllers;

[Authorize]
public class CheckoutController(ICartService cartService, IOrderService orderService, ICouponService couponService, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        var userId = userManager.GetUserId(User)!;
        var cart = await cartService.GetOrCreateCartAsync(userId);
        if (cart.Items.Count == 0)
        {
            return RedirectToAction("Index", "Cart");
        }

        var user = await userManager.GetUserAsync(User);
        var viewModel = new CheckoutViewModel
        {
            Cart = cart,
            AppliedCoupon = cart.CouponCode is null ? null : await couponService.ValidateAsync(cart.CouponCode),
            FullName = $"{user?.FirstName} {user?.LastName}".Trim(),
            Phone = user?.PhoneNumber ?? string.Empty
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        var userId = userManager.GetUserId(User)!;

        if (!ModelState.IsValid)
        {
            model.Cart = await cartService.GetOrCreateCartAsync(userId);
            model.AppliedCoupon = model.Cart.CouponCode is null ? null : await couponService.ValidateAsync(model.Cart.CouponCode);
            return View(nameof(Index), model);
        }

        try
        {
            var order = await orderService.CreateOrderFromCartAsync(userId, new ShippingInfo
            {
                FullName = model.FullName,
                Address = model.Address,
                City = model.City,
                PostalCode = model.PostalCode,
                Phone = model.Phone
            });

            return RedirectToAction("Confirmation", "Orders", new { id = order.Id });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            model.Cart = await cartService.GetOrCreateCartAsync(userId);
            model.AppliedCoupon = model.Cart.CouponCode is null ? null : await couponService.ValidateAsync(model.Cart.CouponCode);
            return View(nameof(Index), model);
        }
    }
}
