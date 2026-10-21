using Electricly.Web.Models;

namespace Electricly.Web.ViewModels.Company;

public class CompanyStorefrontViewModel
{
    public Models.Company Company { get; set; } = null!;
    public List<Product> Products { get; set; } = new();
    public List<SellerReview> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public bool CanReview { get; set; }
    public SellerReview? UserReview { get; set; }
}
