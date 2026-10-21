using Electricly.Web.Models;

namespace Electricly.Web.Services.Payments;

public class SubMerchantRegistration
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? SubMerchantKey { get; init; }

    public static SubMerchantRegistration Ok(string key) => new() { Success = true, SubMerchantKey = key };
    public static SubMerchantRegistration Fail(string error) => new() { Success = false, ErrorMessage = error };
}

public class CheckoutInitiation
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    /// <summary>Sağlayıcının barındırdığı ödeme sayfası (yönlendirme ile).</summary>
    public string? RedirectUrl { get; init; }
    /// <summary>Sayfaya gömülecek ödeme formu HTML'i (iyzico checkout form gibi).</summary>
    public string? HtmlContent { get; init; }

    public static CheckoutInitiation Redirect(string url) => new() { Success = true, RedirectUrl = url };
    public static CheckoutInitiation Embed(string html) => new() { Success = true, HtmlContent = html };
    public static CheckoutInitiation Fail(string error) => new() { Success = false, ErrorMessage = error };
}

public class PaymentConfirmation
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string GroupNumber { get; init; } = string.Empty;
    public string? TransactionId { get; init; }
    /// <summary>OrderItem.Id → sağlayıcının kalem işlem numarası (teslimat onayı ve iade için gerekir).</summary>
    public Dictionary<int, string> ItemTransactionIds { get; init; } = new();

    public static PaymentConfirmation Ok(string groupNumber, string transactionId, Dictionary<int, string>? itemTransactionIds = null) =>
        new() { Success = true, GroupNumber = groupNumber, TransactionId = transactionId, ItemTransactionIds = itemTransactionIds ?? new() };
    public static PaymentConfirmation Fail(string groupNumber, string error) =>
        new() { Success = false, GroupNumber = groupNumber, ErrorMessage = error };
}

public class RefundResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public decimal RefundedAmount { get; init; }

    public static RefundResult Ok(decimal amount) => new() { Success = true, RefundedAmount = amount };
    public static RefundResult Fail(string error) => new() { Success = false, ErrorMessage = error };
}

/// <summary>
/// Pazaryeri modeli ödeme sağlayıcısı soyutlaması. Para akışı üç bacaklıdır:
/// alıcıdan tek çekim → sağlayıcının havuz hesabı → (teslimat onayıyla) satıcı IBAN'ı + platform komisyonu.
/// Somut uygulamalar: FakePaymentGateway (geliştirme/simülasyon), IyzicoPaymentGateway (canlı/sandbox).
/// </summary>
public interface IPaymentGateway
{
    string ProviderName { get; }

    /// <summary>Onaylanan firmayı sağlayıcıya alt üye işyeri olarak kaydeder (IBAN + vergi bilgileri).</summary>
    Task<SubMerchantRegistration> RegisterSubMerchantAsync(Company company);

    /// <summary>Aynı sipariş grubunun tüm alt-siparişleri için tek çekimlik ödeme başlatır.</summary>
    Task<CheckoutInitiation> InitiateCheckoutAsync(List<Order> orders, ApplicationUser buyer, string callbackUrl);

    /// <summary>Sağlayıcı callback'inde gelen token'ı doğrulayıp ödemenin sonucunu döner.</summary>
    Task<PaymentConfirmation> ConfirmPaymentAsync(string token);

    /// <summary>
    /// Siparişin tamamını müşteriye iade eder. Sipariş kalemlerinde sağlayıcı işlem numarası
    /// yoksa (ödeme adımı öncesinden kalan siparişler) sağlayıcıya gidilmez, iade yalnızca
    /// sistem içinde kaydedilir.
    /// </summary>
    Task<RefundResult> RefundOrderAsync(Order order, string reason);
}
