using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = "Company")]
public abstract class SellerAreaControllerBase(ApplicationDbContext context, UserManager<ApplicationUser> userManager) : Controller
{
    protected ApplicationDbContext Context => context;

    protected async Task<(Company? Company, IActionResult? RedirectResult)> RequireApprovedCompanyAsync()
    {
        var (membership, redirect) = await RequireMembershipAsync();
        return (membership?.Company, redirect);
    }

    protected async Task<(CompanyMember? Membership, IActionResult? RedirectResult)> RequireMembershipAsync()
    {
        var userId = userManager.GetUserId(User)!;
        var membership = await context.CompanyMembers.Include(m => m.Company)
            .FirstOrDefaultAsync(m => m.UserId == userId);
        if (membership is null)
        {
            return (null, RedirectToAction("Index", "CompanyRegistration", new { area = "" }));
        }

        if (membership.Company.Status != CompanyStatus.Approved)
        {
            return (null, RedirectToAction("Status", "CompanyRegistration", new { area = "" }));
        }

        return (membership, null);
    }
}
