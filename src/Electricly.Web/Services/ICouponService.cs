using Electricly.Web.Models;

namespace Electricly.Web.Services;

public interface ICouponService
{
    Task<List<Coupon>> GetAllAsync();
    Task<Coupon?> GetByIdAsync(int id);
    Task<Coupon?> ValidateAsync(string code);
    Task CreateAsync(Coupon coupon);
    Task UpdateAsync(int id, Coupon updated);
    Task DeleteAsync(int id);
}
