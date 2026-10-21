using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Electricly.Web.ViewModels.Admin;

public class CouponFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kupon kodu zorunludur.")]
    [Display(Name = "Kupon Kodu")]
    public string Code { get; set; } = string.Empty;

    [Range(0.01, 100, ErrorMessage = "İndirim yüzdesi 0 ile 100 arasında olmalıdır.")]
    [Display(Name = "İndirim Yüzdesi")]
    public decimal DiscountPercentage { get; set; }

    [Display(Name = "Son Geçerlilik Tarihi")]
    [DataType(DataType.Date)]
    public DateTime? ExpiryDate { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Kapsam")]
    public string Scope { get; set; } = "All";

    [Display(Name = "Ürün")]
    public int? ProductId { get; set; }

    [Display(Name = "Kategori")]
    public int? CategoryId { get; set; }

    public List<SelectListItem> ProductOptions { get; set; } = new();
    public List<SelectListItem> CategoryOptions { get; set; } = new();
}
