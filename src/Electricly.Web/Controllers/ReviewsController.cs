using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Controllers;

[Authorize]
public class ReviewsController(IReviewService reviewService, UserManager<ApplicationUser> userManager) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, string productSlug, int rating, string? comment)
    {
        var userId = userManager.GetUserId(User)!;

        if (rating is < 1 or > 5)
        {
            TempData["Error"] = "Puan 1 ile 5 arasında olmalıdır.";
            return RedirectToAction("Details", "Products", new { slug = productSlug });
        }

        if (await reviewService.HasUserReviewedAsync(productId, userId))
        {
            TempData["Error"] = "Bu ürünü zaten değerlendirdiniz.";
            return RedirectToAction("Details", "Products", new { slug = productSlug });
        }

        await reviewService.AddReviewAsync(productId, userId, rating, comment);
        TempData["Message"] = "Değerlendirmeniz için teşekkürler.";
        return RedirectToAction("Details", "Products", new { slug = productSlug });
    }
}
