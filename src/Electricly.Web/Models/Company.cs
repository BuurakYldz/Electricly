namespace Electricly.Web.Models;

public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string TaxNumber { get; set; } = string.Empty;
    public string? TaxOffice { get; set; }
    public string ContactPhone { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public CompanyStatus Status { get; set; } = CompanyStatus.Pending;
    public decimal? CommissionRateOverride { get; set; }

    // Hakediş ödemelerinin gönderileceği hesap ve ödeme kuruluşundaki alt üye işyeri anahtarı
    public string? Iban { get; set; }
    public string? SubMerchantKey { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAt { get; set; }
    public string? RejectionReason { get; set; }

    public string OwnerUserId { get; set; } = string.Empty;
    public ApplicationUser OwnerUser { get; set; } = null!;
}
