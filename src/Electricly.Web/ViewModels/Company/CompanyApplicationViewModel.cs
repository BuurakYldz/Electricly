using System.ComponentModel.DataAnnotations;

namespace Electricly.Web.ViewModels.Company;

public class CompanyApplicationViewModel
{
    [Required(ErrorMessage = "Firma adı zorunludur.")]
    [Display(Name = "Firma Adı / Ticari Unvan")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Slug zorunludur.")]
    public string Slug { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vergi numarası zorunludur.")]
    [Display(Name = "Vergi Numarası")]
    public string TaxNumber { get; set; } = string.Empty;

    [Display(Name = "Vergi Dairesi")]
    public string? TaxOffice { get; set; }

    [Required(ErrorMessage = "İletişim telefonu zorunludur.")]
    [Display(Name = "İletişim Telefonu")]
    public string ContactPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "İletişim e-postası zorunludur.")]
    [EmailAddress]
    [Display(Name = "İletişim E-postası")]
    public string ContactEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "IBAN zorunludur; hakediş ödemeleriniz bu hesaba gönderilir.")]
    [RegularExpression(@"^TR\d{24}$", ErrorMessage = "IBAN 'TR' ile başlamalı ve boşluksuz 26 karakter olmalıdır.")]
    [Display(Name = "IBAN (Hakediş Hesabı)")]
    public string Iban { get; set; } = string.Empty;

    [Display(Name = "Adres")]
    public string? Address { get; set; }

    [Display(Name = "Firma Hakkında")]
    public string? Description { get; set; }

    [Display(Name = "Logo URL")]
    public string? LogoUrl { get; set; }
}
