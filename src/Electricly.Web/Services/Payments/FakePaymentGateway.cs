using Electricly.Web.Models;

namespace Electricly.Web.Services.Payments;

/// <summary>
/// Geliştirme ortamı için simülasyon sağlayıcısı: gerçek para hareketi olmaz.
/// Ödeme sayfası yerine /odeme/simulasyon ekranına yönlendirir; oradaki
/// "başarılı/başarısız" seçimi token içinde callback'e taşınır.
/// </summary>
public class FakePaymentGateway : IPaymentGateway
{
    public string ProviderName => "Simülasyon";

    public Task<SubMerchantRegistration> RegisterSubMerchantAsync(Company company)
    {
        if (string.IsNullOrWhiteSpace(company.Iban))
        {
            return Task.FromResult(SubMerchantRegistration.Fail("Firmanın IBAN bilgisi eksik."));
        }

        return Task.FromResult(SubMerchantRegistration.Ok($"FAKE-SUB-{company.Id}-{Guid.NewGuid():N}"));
    }

    public Task<CheckoutInitiation> InitiateCheckoutAsync(List<Order> orders, ApplicationUser buyer, string callbackUrl)
    {
        var groupNumber = orders[0].GroupNumber;
        var total = orders.Sum(o => o.TotalAmount);
        var url = $"/odeme/simulasyon?groupNumber={Uri.EscapeDataString(groupNumber)}&amount={total.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        return Task.FromResult(CheckoutInitiation.Redirect(url));
    }

    public Task<PaymentConfirmation> ConfirmPaymentAsync(string token)
    {
        // Token biçimi: FAKE-OK-{groupNumber} veya FAKE-FAIL-{groupNumber}
        if (token.StartsWith("FAKE-OK-", StringComparison.Ordinal))
        {
            var groupNumber = token["FAKE-OK-".Length..];
            return Task.FromResult(PaymentConfirmation.Ok(groupNumber, $"FAKE-TXN-{Guid.NewGuid():N}"));
        }

        if (token.StartsWith("FAKE-FAIL-", StringComparison.Ordinal))
        {
            var groupNumber = token["FAKE-FAIL-".Length..];
            return Task.FromResult(PaymentConfirmation.Fail(groupNumber, "Ödeme reddedildi (simülasyon)."));
        }

        return Task.FromResult(PaymentConfirmation.Fail(string.Empty, "Geçersiz ödeme token'ı."));
    }

    public Task<RefundResult> RefundOrderAsync(Models.Order order, string reason) =>
        Task.FromResult(RefundResult.Ok(order.TotalAmount));
}
