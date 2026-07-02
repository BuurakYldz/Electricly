namespace Electricly.Web.Services;

public class ProductFilter
{
    public int? CategoryId { get; set; }
    public string? Search { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? Brand { get; set; }
    public bool InStockOnly { get; set; }
}
