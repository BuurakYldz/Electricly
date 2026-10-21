using System.ComponentModel.DataAnnotations;
using Electricly.Web.Models;

namespace Electricly.Web.ViewModels.Admin;

public class CompanyFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Firma Adı")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Vergi Numarası")]
    public string TaxNumber { get; set; } = string.Empty;

    [Display(Name = "İletişim E-postası")]
    public string ContactEmail { get; set; } = string.Empty;

    [Display(Name = "İletişim Telefonu")]
    public string ContactPhone { get; set; } = string.Empty;

    [Display(Name = "Durum")]
    public CompanyStatus Status { get; set; }

    [Range(0, 100, ErrorMessage = "Komisyon oranı 0-100 arasında olmalıdır.")]
    [Display(Name = "Özel Komisyon Oranı (%)")]
    public decimal? CommissionRateOverride { get; set; }

    [RegularExpression(@"^TR\d{24}$", ErrorMessage = "IBAN 'TR' ile başlamalı ve boşluksuz 26 karakter olmalıdır.")]
    [Display(Name = "IBAN (Hakediş Hesabı)")]
    public string? Iban { get; set; }

    public string? SubMerchantKey { get; set; }
}
