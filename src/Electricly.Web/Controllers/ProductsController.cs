using Electricly.Web.Models;
using Electricly.Web.Services;
using Electricly.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Controllers;

public class ProductsController(IProductService productService, IReviewService reviewService, IWishlistService wishlistService, UserManager<ApplicationUser> userManager) : Controller
{
    private const int PageSize = 12;

    public async Task<IActionResult> Index(int? categoryId, string? search, decimal? minPrice, decimal? maxPrice, string? brand, bool inStockOnly = false, int page = 1)
    {
        var filter = new ProductFilter
        {
            CategoryId = categoryId,
            Search = search,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            Brand = brand,
            InStockOnly = inStockOnly
        };

        var pagedProducts = await productService.GetProductsAsync(filter, page < 1 ? 1 : page, PageSize);
        var products = pagedProducts.Items;
        var userId = userManager.GetUserId(User);

        var viewModel = new ProductListViewModel
        {
            Products = products,
            Categories = await productService.GetCategoriesAsync(),
            Brands = await productService.GetBrandsAsync(),
            SelectedCategoryId = categoryId,
            SearchTerm = search,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            SelectedBrand = brand,
            InStockOnly = inStockOnly,
            CurrentPage = pagedProducts.Page,
            TotalPages = pagedProducts.TotalPages,
            Ratings = await reviewService.GetRatingSummariesAsync(products.Select(p => p.Id)),
            WishlistedProductIds = userId is null
                ? new HashSet<int>()
                : await wishlistService.GetWishlistedProductIdsAsync(userId, products.Select(p => p.Id))
        };

        return View(viewModel);
    }

    public async Task<IActionResult> Details(string slug)
    {
        var product = await productService.GetProductBySlugAsync(slug);
        if (product is null)
        {
            return NotFound();
        }

        var reviews = await reviewService.GetReviewsForProductAsync(product.Id);
        var (average, count) = await reviewService.GetRatingSummaryAsync(product.Id);
        var userId = userManager.GetUserId(User);
        var canReview = userId is not null && !await reviewService.HasUserReviewedAsync(product.Id, userId);
        var isInWishlist = userId is not null && await wishlistService.IsInWishlistAsync(userId, product.Id);
        var relatedProducts = await productService.GetRelatedProductsAsync(product.CategoryId, product.Id, 4);

        var viewModel = new ProductDetailViewModel
        {
            Product = product,
            Reviews = reviews,
            AverageRating = average,
            ReviewCount = count,
            CanReview = canReview,
            IsInWishlist = isInWishlist,
            RelatedProducts = relatedProducts
        };

        return View(viewModel);
    }
}
