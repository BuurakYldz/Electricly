using Electricly.Web.Models;

namespace Electricly.Web.Services;

public interface IReviewService
{
    Task<List<Review>> GetReviewsForProductAsync(int productId);
    Task<(double Average, int Count)> GetRatingSummaryAsync(int productId);
    Task<Dictionary<int, (double Average, int Count)>> GetRatingSummariesAsync(IEnumerable<int> productIds);
    Task<bool> HasUserReviewedAsync(int productId, string userId);
    Task AddReviewAsync(int productId, string userId, int rating, string? comment);
}
