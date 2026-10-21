using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services;
using Electricly.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ProductsController(ApplicationDbContext context, IProductService productService, IProductImportService importService, IProductImageService productImageService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var products = await context.Products.AsNoTracking().Include(p => p.Category)
            .OrderBy(p => p.Name).ToListAsync();
        return View(products);
    }

    public async Task<IActionResult> LowStock()
    {
        var products = await productService.GetLowStockProductsAsync();
        return View(products);
    }

    public async Task<IActionResult> Create()
    {
        var model = new ProductFormViewModel { CategoryOptions = await GetCategoryOptionsAsync() };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.CategoryOptions = await GetCategoryOptionsAsync();
            return View(model);
        }

        string? imageUrl = null;
        if (model.ImageFile is not null)
        {
            try
            {
                imageUrl = await productImageService.SaveImageAsync(model.ImageFile);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(model.ImageFile), ex.Message);
                model.CategoryOptions = await GetCategoryOptionsAsync();
                return View(model);
            }
        }

        context.Products.Add(new Product
        {
            Name = model.Name,
            Slug = model.Slug,
            Sku = model.Sku,
            Brand = model.Brand,
            Description = model.Description,
            Price = model.Price,
            StockQuantity = model.StockQuantity,
            LowStockThreshold = model.LowStockThreshold,
            ImageUrl = imageUrl,
            IsActive = model.IsActive,
            CategoryId = model.CategoryId
        });
        await context.SaveChangesAsync();

        TempData["Message"] = "Ürün oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var product = await context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        var model = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            Sku = product.Sku,
            Brand = product.Brand,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            LowStockThreshold = product.LowStockThreshold,
            ImageUrl = product.ImageUrl,
            IsActive = product.IsActive,
            CategoryId = product.CategoryId,
            CategoryOptions = await GetCategoryOptionsAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.CategoryOptions = await GetCategoryOptionsAsync();
            return View(model);
        }

        var product = await context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        if (model.ImageFile is not null)
        {
            try
            {
                var newImageUrl = await productImageService.SaveImageAsync(model.ImageFile);
                productImageService.DeleteImage(product.ImageUrl);
                product.ImageUrl = newImageUrl;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(model.ImageFile), ex.Message);
                model.CategoryOptions = await GetCategoryOptionsAsync();
                return View(model);
            }
        }

        product.Name = model.Name;
        product.Slug = model.Slug;
        product.Sku = model.Sku;
        product.Brand = model.Brand;
        product.Description = model.Description;
        product.Price = model.Price;
        product.StockQuantity = model.StockQuantity;
        product.LowStockThreshold = model.LowStockThreshold;
        product.IsActive = model.IsActive;
        product.CategoryId = model.CategoryId;
        await context.SaveChangesAsync();

        TempData["Message"] = "Ürün güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        productImageService.DeleteImage(product.ImageUrl);
        context.Products.Remove(product);
        await context.SaveChangesAsync();

        TempData["Message"] = "Ürün silindi.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Import() => View(new ProductImportResult());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile file)
    {
        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Lütfen bir dosya seçin.");
            return View(new ProductImportResult());
        }

        await using var stream = file.OpenReadStream();
        var result = await importService.ImportAsync(stream, file.FileName);

        TempData["Message"] = $"{result.Created} ürün oluşturuldu, {result.Updated} ürün güncellendi.";
        return View(result);
    }

    public IActionResult ImportTemplate()
    {
        const string header = "Name,Sku,Slug,Brand,Description,Price,StockQuantity,LowStockThreshold,CategoryName,ImageUrl,IsActive\n";
        const string sample = "Örnek Ürün,ORN-001,,Örnek Marka,Ürün açıklaması,199.90,50,10,Aydınlatma,,true\n";
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(header + sample)).ToArray();
        return File(bytes, "text/csv", "urun-sablonu.csv");
    }

    private async Task<List<SelectListItem>> GetCategoryOptionsAsync() =>
        await context.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();
}
