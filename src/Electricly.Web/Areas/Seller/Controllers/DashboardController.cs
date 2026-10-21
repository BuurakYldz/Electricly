using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Areas.Seller.Controllers;

public class DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, ICompanyDashboardService dashboardService)
    : SellerAreaControllerBase(context, userManager)
{
    public async Task<IActionResult> Index()
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        ViewBag.CompanyName = company!.Name;
        var data = await dashboardService.GetDashboardDataAsync(company.Id);
        return View(data);
    }
}
