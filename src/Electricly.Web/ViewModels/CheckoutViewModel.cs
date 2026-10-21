using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Electricly.Web.Models;

namespace Electricly.Web.ViewModels;

public class CheckoutViewModel
{
    [ValidateNever]
    public Cart Cart { get; set; } = null!;

    [ValidateNever]
    public Coupon? AppliedCoupon { get; set; }

    [ValidateNever]
    public decimal DiscountAmount { get; set; }

    public decimal Subtotal => Cart?.Items.Sum(i => i.UnitPrice * i.Quantity) ?? 0;
    public decimal Total => Subtotal - DiscountAmount;

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [Display(Name = "Adres")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şehir zorunludur.")]
    [Display(Name = "Şehir")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Posta kodu zorunludur.")]
    [Display(Name = "Posta Kodu")]
    public string PostalCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string Phone { get; set; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Siparişi tamamlamak için sözleşmeleri onaylamanız gerekir.")]
    public bool AcceptTerms { get; set; }
}
