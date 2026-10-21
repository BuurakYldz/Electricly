using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.ViewModels.Company;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Controllers;

[Route("firma")]
public class StoreController(ApplicationDbContext context, UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet("{slug}")]
    public async Task<IActionResult> Show(string slug)
    {
        var company = await context.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Slug == slug && c.Status == CompanyStatus.Approved);
        if (company is null)
        {
            return NotFound();
        }

        var products = await context.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.CompanyId == company.Id && p.IsActive && p.ApprovalStatus == ProductApprovalStatus.Approved)
            .OrderBy(p => p.Name)
            .ToListAsync();

        var reviews = await context.SellerReviews.AsNoTracking().Include(r => r.User)
            .Where(r => r.CompanyId == company.Id)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var userId = userManager.GetUserId(User);
        var canReview = false;
        SellerReview? userReview = null;
        if (userId is not null)
        {
            canReview = await context.Orders.AsNoTracking()
                .AnyAsync(o => o.UserId == userId && o.CompanyId == company.Id && o.Status == OrderStatus.Delivered);
            userReview = reviews.FirstOrDefault(r => r.UserId == userId);
        }

        return View(new CompanyStorefrontViewModel
        {
            Company = company,
            Products = products,
            Reviews = reviews,
            AverageRating = reviews.Count > 0 ? reviews.Average(r => r.Rating) : 0,
            ReviewCount = reviews.Count,
            CanReview = canReview,
            UserReview = userReview
        });
    }

    [Authorize]
    [HttpPost("{slug}/degerlendir")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(string slug, int rating, string? comment)
    {
        var company = await context.Companies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Slug == slug && c.Status == CompanyStatus.Approved);
        if (company is null)
        {
            return NotFound();
        }

        var userId = userManager.GetUserId(User)!;
        var hasDeliveredOrder = await context.Orders.AsNoTracking()
            .AnyAsync(o => o.UserId == userId && o.CompanyId == company.Id && o.Status == OrderStatus.Delivered);
        if (!hasDeliveredOrder)
        {
            TempData["Error"] = "Bu satıcıyı değerlendirmek için ondan teslim edilmiş bir siparişiniz olmalı.";
            return RedirectToAction(nameof(Show), new { slug });
        }

        if (rating is < 1 or > 5)
        {
            TempData["Error"] = "Puan 1 ile 5 arasında olmalıdır.";
            return RedirectToAction(nameof(Show), new { slug });
        }

        var review = await context.SellerReviews
            .FirstOrDefaultAsync(r => r.CompanyId == company.Id && r.UserId == userId);
        if (review is null)
        {
            context.SellerReviews.Add(new SellerReview
            {
                CompanyId = company.Id,
                UserId = userId,
                Rating = rating,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim()
            });
        }
        else
        {
            review.Rating = rating;
            review.Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            review.CreatedAt = DateTime.UtcNow;
        }

        await context.SaveChangesAsync();
        TempData["Message"] = "Değerlendirmeniz kaydedildi.";
        return RedirectToAction(nameof(Show), new { slug });
    }
}
