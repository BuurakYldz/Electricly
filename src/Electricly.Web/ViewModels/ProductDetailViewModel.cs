using Electricly.Web.Models;

namespace Electricly.Web.ViewModels;

public class ProductDetailViewModel
{
    public Product Product { get; set; } = null!;
    public List<Review> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public bool CanReview { get; set; }
    public bool IsInWishlist { get; set; }
    public List<Product> RelatedProducts { get; set; } = new();
}
