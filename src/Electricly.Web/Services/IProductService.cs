using Electricly.Web.Models;

namespace Electricly.Web.Services;

public interface IProductService
{
    Task<List<Category>> GetCategoriesAsync();
    Task<List<Product>> GetProductsAsync(ProductFilter filter);
    Task<List<string>> GetBrandsAsync();
    Task<Product?> GetProductBySlugAsync(string slug);
    Task<List<Product>> GetRelatedProductsAsync(int categoryId, int excludeProductId, int count);
}
