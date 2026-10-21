using System.Globalization;
using Electricly.Web.Models;
using Iyzipay;
using Iyzipay.Model;
using Iyzipay.Request;
using Microsoft.Extensions.Options;

namespace Electricly.Web.Services.Payments;

/// <summary>
/// iyzico Pazaryeri adaptörü. Para akışı: alıcıdan tek çekim → iyzico havuz hesabı →
/// (teslimat onayıyla) satıcı payı firmanın IBAN'ına, komisyon platform hesabında kalır.
/// </summary>
public class IyzicoPaymentGateway(IOptions<IyzicoOptions> options, IHttpContextAccessor httpContextAccessor) : IPaymentGateway
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private readonly Iyzipay.Options _options = new()
    {
        ApiKey = options.Value.ApiKey,
        SecretKey = options.Value.SecretKey,
        BaseUrl = options.Value.BaseUrl
    };

    public string ProviderName => "iyzico";

    public async Task<SubMerchantRegistration> RegisterSubMerchantAsync(Models.Company company)
    {
        if (string.IsNullOrWhiteSpace(company.Iban))
        {
            return SubMerchantRegistration.Fail("Firmanın IBAN bilgisi eksik; önce IBAN girilmelidir.");
        }

        var request = new CreateSubMerchantRequest
        {
            Locale = Locale.TR.ToString(),
            ConversationId = $"submerchant-{company.Id}",
            SubMerchantExternalId = company.Id.ToString(),
            SubMerchantType = SubMerchantType.LIMITED_OR_JOINT_STOCK_COMPANY.ToString(),
            Name = company.Name,
            LegalCompanyTitle = company.Name,
            Email = company.ContactEmail,
            GsmNumber = NormalizePhone(company.ContactPhone),
            Address = string.IsNullOrWhiteSpace(company.Address) ? "Adres belirtilmedi" : company.Address,
            TaxNumber = company.TaxNumber,
            TaxOffice = string.IsNullOrWhiteSpace(company.TaxOffice) ? "Belirtilmedi" : company.TaxOffice,
            Iban = company.Iban,
            Currency = Currency.TRY.ToString()
        };

        var result = await SubMerchant.Create(request, _options);
        return result.Status == "success"
            ? SubMerchantRegistration.Ok(result.SubMerchantKey)
            : SubMerchantRegistration.Fail($"iyzico alt üye işyeri kaydı başarısız: {result.ErrorMessage} ({result.ErrorCode})");
    }

    public async Task<CheckoutInitiation> InitiateCheckoutAsync(List<Models.Order> orders, ApplicationUser buyer, string callbackUrl)
    {
        var groupNumber = orders[0].GroupNumber;
        var shipping = orders[0];
        var allItems = orders.SelectMany(o => o.Items.Select(i => (Order: o, Item: i))).ToList();

        var basketItems = new List<BasketItem>();
        foreach (var (order, item) in allItems)
        {
            var gross = item.UnitPrice * item.Quantity;
            var basketItem = new BasketItem
            {
                Id = item.Id.ToString(),
                Name = item.ProductName,
                Category1 = "Elektrik",
                ItemType = BasketItemType.PHYSICAL.ToString(),
                Price = gross.ToString("0.00", Inv)
            };

            // Alt üye işyeri kaydı olan satıcılarda bölüşüm iyzico tarafında otomatik yapılır.
            // Kayıt yoksa (hesapta pazaryeri modeli kapalıysa) kalem normal tahsil edilir;
            // satıcı payı platform hesabına düşer ve manuel hakediş sistemiyle ödenir.
            var subMerchantKey = item.CompanyId is not null ? order.Company?.SubMerchantKey : null;
            if (!string.IsNullOrWhiteSpace(subMerchantKey))
            {
                // Satıcı payı: kalem tutarı − komisyon − satıcının karşıladığı indirim payı.
                // Platform kuponu indirimi satıcı payından düşülmez (platform karşılar).
                var sellerFundedDiscount = order.DiscountAmount - order.PlatformFundedDiscount;
                var orderGross = order.Items.Sum(i => i.UnitPrice * i.Quantity);
                var itemDiscountShare = orderGross > 0 ? Math.Round(sellerFundedDiscount * gross / orderGross, 2) : 0m;
                var subMerchantPrice = gross - item.CommissionAmount - itemDiscountShare;

                basketItem.SubMerchantKey = subMerchantKey;
                basketItem.SubMerchantPrice = subMerchantPrice.ToString("0.00", Inv);
            }

            basketItems.Add(basketItem);
        }

        var grossTotal = allItems.Sum(x => x.Item.UnitPrice * x.Item.Quantity);
        var paidTotal = orders.Sum(o => o.TotalAmount);
        var ip = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        if (ip is "::1")
        {
            ip = "127.0.0.1";
        }

        var request = new CreateCheckoutFormInitializeRequest
        {
            Locale = Locale.TR.ToString(),
            ConversationId = groupNumber,
            Price = grossTotal.ToString("0.00", Inv),
            PaidPrice = paidTotal.ToString("0.00", Inv),
            Currency = Currency.TRY.ToString(),
            BasketId = groupNumber,
            PaymentGroup = PaymentGroup.PRODUCT.ToString(),
            CallbackUrl = callbackUrl,
            Buyer = new Buyer
            {
                Id = buyer.Id,
                Name = string.IsNullOrWhiteSpace(buyer.FirstName) ? "Müşteri" : buyer.FirstName,
                Surname = string.IsNullOrWhiteSpace(buyer.LastName) ? "Electricly" : buyer.LastName,
                Email = buyer.Email,
                GsmNumber = NormalizePhone(shipping.ShippingPhone),
                // TCKN toplamıyoruz; iyzico zorunlu tuttuğu için sabit değer gönderilir (e-fatura aşamasında gerçek alan eklenecek)
                IdentityNumber = "11111111111",
                RegistrationAddress = shipping.ShippingAddress,
                City = shipping.ShippingCity,
                Country = "Turkey",
                Ip = ip
            },
            ShippingAddress = new Address
            {
                ContactName = shipping.ShippingFullName,
                City = shipping.ShippingCity,
                Country = "Turkey",
                Description = shipping.ShippingAddress,
                ZipCode = shipping.ShippingPostalCode
            },
            BillingAddress = new Address
            {
                ContactName = shipping.ShippingFullName,
                City = shipping.ShippingCity,
                Country = "Turkey",
                Description = shipping.ShippingAddress,
                ZipCode = shipping.ShippingPostalCode
            },
            BasketItems = basketItems
        };

        var result = await CheckoutFormInitialize.Create(request, _options);
        if (result.Status != "success")
        {
            return CheckoutInitiation.Fail($"Ödeme başlatılamadı: {result.ErrorMessage} ({result.ErrorCode})");
        }

        // iyzico'nun barındırdığı ödeme sayfasına yönlendir; 3D Secure orada yürür
        return !string.IsNullOrWhiteSpace(result.PaymentPageUrl)
            ? CheckoutInitiation.Redirect(result.PaymentPageUrl)
            : CheckoutInitiation.Embed(result.CheckoutFormContent);
    }

    public async Task<PaymentConfirmation> ConfirmPaymentAsync(string token)
    {
        var result = await CheckoutForm.Retrieve(new RetrieveCheckoutFormRequest { Token = token }, _options);
        var groupNumber = result.ConversationId ?? result.BasketId ?? string.Empty;

        if (result.Status != "success" || result.PaymentStatus != "SUCCESS")
        {
            return PaymentConfirmation.Fail(groupNumber, result.ErrorMessage ?? "Ödeme tamamlanamadı.");
        }

        var itemTransactions = new Dictionary<int, string>();
        foreach (var paymentItem in result.PaymentItems ?? new List<PaymentItem>())
        {
            if (int.TryParse(paymentItem.ItemId, out var orderItemId) && paymentItem.PaymentTransactionId is not null)
            {
                itemTransactions[orderItemId] = paymentItem.PaymentTransactionId;
            }
        }

        return PaymentConfirmation.Ok(groupNumber, result.PaymentId, itemTransactions);
    }

    public async Task<RefundResult> RefundOrderAsync(Models.Order order, string reason)
    {
        var refundable = order.Items.Where(i => !string.IsNullOrWhiteSpace(i.PaymentTransactionId)).ToList();
        if (refundable.Count == 0)
        {
            // Ödeme adımı devreye girmeden önce oluşmuş veya simülasyonla ödenmiş sipariş:
            // sağlayıcıda karşılığı yok, iade yalnızca sistem içinde kaydedilir.
            return RefundResult.Ok(order.TotalAmount);
        }

        var ip = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        if (ip is "::1")
        {
            ip = "127.0.0.1";
        }

        // Müşterinin ödediği tutar kalemlere ciro oranında dağıtılır; son kalem yuvarlama farkını üstlenir
        var orderGross = order.Items.Sum(i => i.UnitPrice * i.Quantity);
        var remaining = order.TotalAmount;
        var refundedTotal = 0m;

        for (var index = 0; index < refundable.Count; index++)
        {
            var item = refundable[index];
            var isLast = index == refundable.Count - 1;
            var itemGross = item.UnitPrice * item.Quantity;
            var itemPaid = isLast
                ? remaining
                : Math.Round(order.TotalAmount * itemGross / orderGross, 2);
            remaining -= itemPaid;

            if (itemPaid <= 0)
            {
                continue;
            }

            var request = new CreateRefundRequest
            {
                Locale = Locale.TR.ToString(),
                ConversationId = order.OrderNumber,
                PaymentTransactionId = item.PaymentTransactionId,
                Price = itemPaid.ToString("0.00", Inv),
                Currency = Currency.TRY.ToString(),
                Ip = ip,
                Description = reason
            };

            var result = await Refund.Create(request, _options);
            if (result.Status != "success")
            {
                return RefundResult.Fail(
                    $"'{item.ProductName}' kalemi iade edilemedi: {result.ErrorMessage} ({result.ErrorCode}). " +
                    $"Bu siparişte {refundedTotal.ToString("N2", Inv)} ₺ iade edildi, kalanı iyzico panelinden manuel tamamlanmalı.");
            }

            refundedTotal += itemPaid;
        }

        return RefundResult.Ok(refundedTotal);
    }

    private static string NormalizePhone(string? phone)
    {
        var digits = new string((phone ?? "").Where(char.IsDigit).ToArray());
        if (digits.StartsWith("90") && digits.Length == 12)
        {
            return $"+{digits}";
        }

        if (digits.StartsWith('0') && digits.Length == 11)
        {
            return $"+9{digits}";
        }

        return digits.Length == 10 ? $"+90{digits}" : "+905000000000";
    }
}
