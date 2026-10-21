using Electricly.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CommissionController(ICommissionReportService reportService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var data = await reportService.GetReportAsync();
        return View(data);
    }
}
