using Electricly.Web.Models;

namespace Electricly.Web.Services;

public class CouponApplicationResult
{
    public bool Success { get; set; }
    public Coupon? Coupon { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? ErrorMessage { get; set; }

    public static CouponApplicationResult Fail(string message) => new() { Success = false, ErrorMessage = message };

    public static CouponApplicationResult Ok(Coupon coupon, decimal discountAmount) =>
        new() { Success = true, Coupon = coupon, DiscountAmount = discountAmount };
}
