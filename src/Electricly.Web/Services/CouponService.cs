using Electricly.Web.Data;
using Electricly.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Electricly.Web.Services;

public class CouponService(ApplicationDbContext context) : ICouponService
{
    public Task<List<Coupon>> GetAllAsync() =>
        context.Coupons.AsNoTracking().Include(c => c.Product).Include(c => c.Category).Include(c => c.Company)
            .OrderByDescending(c => c.Id).ToListAsync();

    public Task<Coupon?> GetByIdAsync(int id) =>
        context.Coupons.AsNoTracking().Include(c => c.Product).Include(c => c.Category)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<CouponApplicationResult> EvaluateAsync(string code, ICollection<CartItem> items)
    {
        if (items.Count == 0)
        {
            return CouponApplicationResult.Fail("Sepetiniz boş.");
        }

        var coupon = await context.Coupons.AsNoTracking().Include(c => c.Product).Include(c => c.Category).Include(c => c.Company)
            .FirstOrDefaultAsync(c =>
                c.Code == code &&
                c.IsActive &&
                (c.ExpiryDate == null || c.ExpiryDate >= DateTime.UtcNow));

        if (coupon is null)
        {
            return CouponApplicationResult.Fail("Kupon kodu geçersiz veya süresi dolmuş.");
        }

        // Firma kuponu yalnızca o firmanın ürünlerinde geçerlidir
        ICollection<CartItem> scopedItems = items;
        if (coupon.CompanyId.HasValue)
        {
            scopedItems = items.Where(i => i.Product.CompanyId == coupon.CompanyId.Value).ToList();
            if (scopedItems.Count == 0)
            {
                return CouponApplicationResult.Fail($"Bu kupon yalnızca '{coupon.Company?.Name}' satıcısının ürünleri için geçerlidir.");
            }
        }

        List<CartItem> qualifyingItems;
        if (coupon.ProductId.HasValue)
        {
            qualifyingItems = scopedItems.Where(i => i.ProductId == coupon.ProductId.Value).ToList();
            if (qualifyingItems.Count == 0)
            {
                return CouponApplicationResult.Fail($"Bu kupon yalnızca '{coupon.Product?.Name}' ürünü için geçerlidir.");
            }
        }
        else if (coupon.CategoryId.HasValue)
        {
            qualifyingItems = scopedItems.Where(i => i.Product.CategoryId == coupon.CategoryId.Value).ToList();
            if (qualifyingItems.Count == 0)
            {
                return CouponApplicationResult.Fail($"Bu kupon yalnızca '{coupon.Category?.Name}' kategorisindeki ürünler için geçerlidir.");
            }
        }
        else
        {
            qualifyingItems = scopedItems.ToList();
        }

        var qualifyingTotal = qualifyingItems.Sum(i => i.UnitPrice * i.Quantity);
        var discountAmount = Math.Round(qualifyingTotal * coupon.DiscountPercentage / 100, 2);

        return CouponApplicationResult.Ok(coupon, discountAmount);
    }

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
        coupon.ProductId = updated.ProductId;
        coupon.CategoryId = updated.CategoryId;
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
