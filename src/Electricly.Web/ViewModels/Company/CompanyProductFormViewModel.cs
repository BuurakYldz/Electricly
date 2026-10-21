using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Electricly.Web.ViewModels.Company;

public class CompanyProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ürün adı zorunludur.")]
    [Display(Name = "Ürün Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Slug zorunludur.")]
    public string Slug { get; set; } = string.Empty;

    [Required(ErrorMessage = "SKU zorunludur.")]
    public string Sku { get; set; } = string.Empty;

    [Display(Name = "Marka")]
    public string? Brand { get; set; }

    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Fiyat 0'dan büyük olmalıdır.")]
    [Display(Name = "Fiyat")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Stok negatif olamaz.")]
    [Display(Name = "Stok Adedi")]
    public int StockQuantity { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Düşük stok eşiği negatif olamaz.")]
    [Display(Name = "Düşük Stok Eşiği")]
    public int LowStockThreshold { get; set; } = 10;

    public string? ImageUrl { get; set; }

    [Display(Name = "Ürün Görseli")]
    public IFormFile? ImageFile { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "Kategori seçilmelidir.")]
    [Display(Name = "Kategori")]
    public int CategoryId { get; set; }

    public List<SelectListItem> CategoryOptions { get; set; } = new();
}
