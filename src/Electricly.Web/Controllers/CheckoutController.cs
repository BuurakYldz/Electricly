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
            FullName = $"{user?.FirstName} {user?.LastName}".Trim(),
            Phone = user?.PhoneNumber ?? string.Empty
        };
        await ApplyCouponAsync(viewModel, cart);

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel model)
    {
        var userId = userManager.GetUserId(User)!;

        if (!ModelState.IsValid)
        {
            var cart = await cartService.GetOrCreateCartAsync(userId);
            await ApplyCouponAsync(model, cart);
            return View(nameof(Index), model);
        }

        try
        {
            var orders = await orderService.CreateOrderFromCartAsync(userId, new ShippingInfo
            {
                FullName = model.FullName,
                Address = model.Address,
                City = model.City,
                PostalCode = model.PostalCode,
                Phone = model.Phone
            });

            return RedirectToAction("Pay", "Payment", new { groupNumber = orders[0].GroupNumber });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            var cart = await cartService.GetOrCreateCartAsync(userId);
            await ApplyCouponAsync(model, cart);
            return View(nameof(Index), model);
        }
    }

    private async Task ApplyCouponAsync(CheckoutViewModel model, Cart cart)
    {
        model.Cart = cart;
        if (cart.CouponCode is null)
        {
            return;
        }

        var result = await couponService.EvaluateAsync(cart.CouponCode, cart.Items);
        if (result.Success)
        {
            model.AppliedCoupon = result.Coupon;
            model.DiscountAmount = result.DiscountAmount;
        }
    }
}
