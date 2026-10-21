using Electricly.Web.Data;
using Electricly.Web.Models;
using Electricly.Web.Services;
using Electricly.Web.ViewModels.Company;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Areas.Seller.Controllers;

public class ProductsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IProductImageService productImageService)
    : SellerAreaControllerBase(context, userManager)
{
    public async Task<IActionResult> Index()
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var products = await Context.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.CompanyId == company!.Id)
            .OrderBy(p => p.Name).ToListAsync();
        return View(products);
    }

    public async Task<IActionResult> Create()
    {
        var (_, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var model = new CompanyProductFormViewModel { CategoryOptions = await GetCategoryOptionsAsync() };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompanyProductFormViewModel model)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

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

        Context.Products.Add(new Product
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
            CategoryId = model.CategoryId,
            CompanyId = company!.Id,
            ApprovalStatus = ProductApprovalStatus.Pending
        });
        await Context.SaveChangesAsync();

        TempData["Message"] = "Ürün oluşturuldu; admin onayının ardından satışa açılacak.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var product = await Context.Products.FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == company!.Id);
        if (product is null)
        {
            return NotFound();
        }

        var model = new CompanyProductFormViewModel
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
    public async Task<IActionResult> Edit(int id, CompanyProductFormViewModel model)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        if (!ModelState.IsValid)
        {
            model.CategoryOptions = await GetCategoryOptionsAsync();
            return View(model);
        }

        var product = await Context.Products.FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == company!.Id);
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

        // Reddedilmiş ürün düzenlenince yeniden onaya girer; onaylı ürünler onayını korur
        if (product.ApprovalStatus == ProductApprovalStatus.Rejected)
        {
            product.ApprovalStatus = ProductApprovalStatus.Pending;
            product.ModerationNote = null;
        }

        await Context.SaveChangesAsync();

        TempData["Message"] = "Ürün güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (company, redirect) = await RequireApprovedCompanyAsync();
        if (redirect is not null)
        {
            return redirect;
        }

        var product = await Context.Products.FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == company!.Id);
        if (product is null)
        {
            return NotFound();
        }

        productImageService.DeleteImage(product.ImageUrl);
        Context.Products.Remove(product);
        await Context.SaveChangesAsync();

        TempData["Message"] = "Ürün silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<SelectListItem>> GetCategoryOptionsAsync() =>
        await Context.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();
}
