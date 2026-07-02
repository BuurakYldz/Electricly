using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class CouponService(ApplicationDbContext context) : ICouponService
{
    public Task<List<Coupon>> GetAllAsync() =>
        context.Coupons.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync();

    public Task<Coupon?> GetByIdAsync(int id) =>
        context.Coupons.FindAsync(id).AsTask();

    public Task<Coupon?> ValidateAsync(string code) =>
        context.Coupons.AsNoTracking().FirstOrDefaultAsync(c =>
            c.Code == code &&
            c.IsActive &&
            (c.ExpiryDate == null || c.ExpiryDate >= DateTime.UtcNow));

    public async Task CreateAsync(Coupon coupon)
    {
        context.Coupons.Add(coupon);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(int id, Coupon updated)
    {
        var coupon = await context.Coupons.FindAsync(id);
        if (coupon is null)
        {
            return;
        }

        coupon.Code = updated.Code;
        coupon.DiscountPercentage = updated.DiscountPercentage;
        coupon.ExpiryDate = updated.ExpiryDate;
        coupon.IsActive = updated.IsActive;
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var coupon = await context.Coupons.FindAsync(id);
        if (coupon is null)
        {
            return;
        }

        context.Coupons.Remove(coupon);
        await context.SaveChangesAsync();
    }
}
