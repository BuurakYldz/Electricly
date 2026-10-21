using Electricly.Web.Models;

namespace Electricly.Web.ViewModels;

public class ProductListViewModel
{
    public List<Product> Products { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public List<string> Brands { get; set; } = new();
    public int? SelectedCategoryId { get; set; }
    public string? SearchTerm { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? SelectedBrand { get; set; }
    public bool InStockOnly { get; set; }
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public Dictionary<int, (double Average, int Count)> Ratings { get; set; } = new();
    public HashSet<int> WishlistedProductIds { get; set; } = new();
}
