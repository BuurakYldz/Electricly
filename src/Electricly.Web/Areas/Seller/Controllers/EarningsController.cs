using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Areas.Seller.Controllers;

public class EarningsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IPayoutService payoutService)
    : SellerAreaControllerBase(context, userManager)
{
    public async Task<IActionResult> Index()
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var statement = await payoutService.GetCompanyStatementAsync(company!.Id);
        return View(statement);
    }
}
