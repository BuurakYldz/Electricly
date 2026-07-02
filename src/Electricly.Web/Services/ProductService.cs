using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class ProductService(ApplicationDbContext context) : IProductService
{
    public Task<List<Category>> GetCategoriesAsync() =>
        context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public Task<List<Product>> GetProductsAsync(ProductFilter filter)
    {
        var query = context.Products.AsNoTracking().Include(p => p.Category).Where(p => p.IsActive);

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, $"%{filter.Search}%") ||
                (p.Brand != null && EF.Functions.ILike(p.Brand, $"%{filter.Search}%")));
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(p => p.Price >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= filter.MaxPrice.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Brand))
        {
            query = query.Where(p => p.Brand == filter.Brand);
        }

        if (filter.InStockOnly)
        {
            query = query.Where(p => p.StockQuantity > 0);
        }

        return query.OrderBy(p => p.Name).ToListAsync();
    }

    public Task<List<string>> GetBrandsAsync() =>
        context.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Brand != null)
            .Select(p => p.Brand!)
            .Distinct()
            .OrderBy(b => b)
            .ToListAsync();

    public Task<Product?> GetProductBySlugAsync(string slug) =>
        context.Products.AsNoTracking().Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);

    public Task<List<Product>> GetRelatedProductsAsync(int categoryId, int excludeProductId, int count) =>
        context.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.CategoryId == categoryId && p.Id != excludeProductId)
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();
}
