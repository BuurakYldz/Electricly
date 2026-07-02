using Electricly.Web.Models;

namespace Electricly.Web.ViewModels;

public class CartViewModel
{
    public Cart Cart { get; set; } = null!;
    public Coupon? AppliedCoupon { get; set; }

    public decimal Subtotal => Cart.Items.Sum(i => i.UnitPrice * i.Quantity);
    public decimal DiscountAmount => AppliedCoupon is null ? 0 : Math.Round(Subtotal * AppliedCoupon.DiscountPercentage / 100, 2);
    public decimal Total => Subtotal - DiscountAmount;
}
