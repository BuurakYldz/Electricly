using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class ReviewService(ApplicationDbContext context) : IReviewService
{
    public Task<List<Review>> GetReviewsForProductAsync(int productId) =>
        context.Reviews.AsNoTracking().Include(r => r.User)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

    public async Task<(double Average, int Count)> GetRatingSummaryAsync(int productId)
    {
        var ratings = await context.Reviews.AsNoTracking()
            .Where(r => r.ProductId == productId)
            .Select(r => r.Rating)
            .ToListAsync();

        return ratings.Count == 0 ? (0, 0) : (ratings.Average(), ratings.Count);
    }

    public async Task<Dictionary<int, (double Average, int Count)>> GetRatingSummariesAsync(IEnumerable<int> productIds)
    {
        var idList = productIds.ToList();
        var grouped = await context.Reviews.AsNoTracking()
            .Where(r => idList.Contains(r.ProductId))
            .GroupBy(r => r.ProductId)
            .Select(g => new { ProductId = g.Key, Average = g.Average(r => r.Rating), Count = g.Count() })
            .ToListAsync();

        return grouped.ToDictionary(g => g.ProductId, g => (g.Average, g.Count));
    }

    public Task<bool> HasUserReviewedAsync(int productId, string userId) =>
        context.Reviews.AnyAsync(r => r.ProductId == productId && r.UserId == userId);

    public async Task AddReviewAsync(int productId, string userId, int rating, string? comment)
    {
        context.Reviews.Add(new Review
        {
            ProductId = productId,
            UserId = userId,
            Rating = Math.Clamp(rating, 1, 5),
            Comment = comment
        });
        await context.SaveChangesAsync();
    }
}
