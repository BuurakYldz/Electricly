using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Electricly.Web.Models;
using Electricly.Web.Services;

namespace Electricly.Web.Controllers;

public class HomeController(IProductService productService) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Categories = await productService.GetCategoriesAsync();
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [Route("sozlesmeler/mesafeli-satis")]
    public IActionResult DistanceSalesAgreement()
    {
        return View();
    }

    [Route("sozlesmeler/on-bilgilendirme")]
    public IActionResult PreliminaryInformation()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
