using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class ProductService(ApplicationDbContext context) : IProductService
{
    public Task<List<Category>> GetCategoriesAsync() =>
        context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public async Task<PagedResult<Product>> GetProductsAsync(ProductFilter filter, int page, int pageSize)
    {
        var query = context.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.ApprovalStatus == ProductApprovalStatus.Approved);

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

        query = query.OrderBy(p => p.Name);

        var totalCount = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        return new PagedResult<Product>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public Task<List<string>> GetBrandsAsync() =>
        context.Products.AsNoTracking()
            .Where(p => p.IsActive && p.ApprovalStatus == ProductApprovalStatus.Approved && p.Brand != null)
            .Select(p => p.Brand!)
            .Distinct()
            .OrderBy(b => b)
            .ToListAsync();

    public Task<Product?> GetProductBySlugAsync(string slug) =>
        context.Products.AsNoTracking().Include(p => p.Category).Include(p => p.Company)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive && p.ApprovalStatus == ProductApprovalStatus.Approved);

    public Task<List<Product>> GetRelatedProductsAsync(int categoryId, int excludeProductId, int count) =>
        context.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.ApprovalStatus == ProductApprovalStatus.Approved
                && p.CategoryId == categoryId && p.Id != excludeProductId)
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();

    public Task<List<Product>> GetLowStockProductsAsync() =>
        context.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.StockQuantity <= p.LowStockThreshold)
            .OrderBy(p => p.StockQuantity)
            .ToListAsync();

    public Task<int> GetLowStockCountAsync() =>
        context.Products.CountAsync(p => p.IsActive && p.StockQuantity <= p.LowStockThreshold);
}
