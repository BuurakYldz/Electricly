using Electricly.Web.Models;

namespace Electricly.Web.Services;

public interface IProductService
{
    Task<List<Category>> GetCategoriesAsync();
    Task<PagedResult<Product>> GetProductsAsync(ProductFilter filter, int page, int pageSize);
    Task<List<string>> GetBrandsAsync();
    Task<Product?> GetProductBySlugAsync(string slug);
    Task<List<Product>> GetRelatedProductsAsync(int categoryId, int excludeProductId, int count);
    Task<List<Product>> GetLowStockProductsAsync();
    Task<int> GetLowStockCountAsync();
}
