using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Electricly.Web.ViewModels.Company;

public class SellerCouponFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kupon kodu zorunludur.")]
    [Display(Name = "Kupon Kodu")]
    public string Code { get; set; } = string.Empty;

    [Range(0.01, 100, ErrorMessage = "İndirim oranı 0 ile 100 arasında olmalıdır.")]
    [Display(Name = "İndirim Oranı (%)")]
    public decimal DiscountPercentage { get; set; }

    [Display(Name = "Son Kullanma Tarihi")]
    [DataType(DataType.Date)]
    public DateTime? ExpiryDate { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Ürün Kapsamı (opsiyonel)")]
    public int? ProductId { get; set; }

    public List<SelectListItem> ProductOptions { get; set; } = new();
}
