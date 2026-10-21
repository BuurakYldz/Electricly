using Electricly.Web.Models;

namespace Electricly.Web.Services;

public interface ICouponService
{
    Task<List<Coupon>> GetAllAsync();
    Task<Coupon?> GetByIdAsync(int id);
    Task<CouponApplicationResult> EvaluateAsync(string code, ICollection<CartItem> items);
    Task CreateAsync(Coupon coupon);
    Task UpdateAsync(int id, Coupon updated);
    Task DeleteAsync(int id);
}
