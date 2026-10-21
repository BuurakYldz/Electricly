using Electricly.Web.Models;
using Electricly.Web.Services;
using Electricly.Web.Services.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Electricly.Web.Controllers;

[Route("odeme")]
public class PaymentController(IOrderService orderService, IPaymentGateway paymentGateway, UserManager<ApplicationUser> userManager) : Controller
{
    [Authorize]
    [HttpGet("{groupNumber}")]
    public async Task<IActionResult> Pay(string groupNumber)
    {
        var userId = userManager.GetUserId(User)!;

        // Önceki denemede ödeme alınamadıysa stok serbest bırakılmıştır; ödeme sayfasına
        // gitmeden önce yeniden rezerve et ki müşteri stokta olmayan ürüne para ödemesin.
        var (reserved, stockError) = await orderService.TryReserveStockForPaymentAsync(groupNumber, userId);
        if (!reserved)
        {
            TempData["Message"] = stockError;
            return RedirectToAction("Index", "Orders");
        }

        var orders = await orderService.GetUnpaidOrdersByGroupAsync(groupNumber, userId);
        if (orders.Count == 0)
        {
            return NotFound();
        }

        var user = await userManager.GetUserAsync(User);
        var callbackUrl = Url.Action(nameof(Callback), "Payment", null, Request.Scheme)!;
        var initiation = await paymentGateway.InitiateCheckoutAsync(orders, user!, callbackUrl);

        if (!initiation.Success)
        {
            TempData["Message"] = initiation.ErrorMessage ?? "Ödeme başlatılamadı.";
            return RedirectToAction("Index", "Orders");
        }

        if (initiation.RedirectUrl is not null)
        {
            return Redirect(initiation.RedirectUrl);
        }

        // Gömülü ödeme formu (iyzico checkout form senaryosu)
        return View("EmbeddedForm", initiation.HtmlContent);
    }

    // Simülasyon sağlayıcısının "ödeme sayfası" — yalnızca FakePaymentGateway aktifken erişilebilir
    [Authorize]
    [HttpGet("simulasyon")]
    public IActionResult Simulation(string groupNumber, decimal amount)
    {
        if (paymentGateway is not FakePaymentGateway)
        {
            return NotFound();
        }

        ViewBag.GroupNumber = groupNumber;
        ViewBag.Amount = amount;
        return View();
    }

    // Ödeme kuruluşu callback'i: sağlayıcı 3D Secure sonrası buraya POST eder.
    // Dış kaynaklı istek olduğundan antiforgery doğrulaması yapılamaz.
    [IgnoreAntiforgeryToken]
    [HttpPost("callback")]
    public async Task<IActionResult> Callback(string token)
    {
        var confirmation = await paymentGateway.ConfirmPaymentAsync(token);
        if (string.IsNullOrEmpty(confirmation.GroupNumber))
        {
            return BadRequest();
        }

        if (confirmation.Success)
        {
            await orderService.MarkGroupPaidAsync(confirmation.GroupNumber, paymentGateway.ProviderName, confirmation.TransactionId!, confirmation.ItemTransactionIds);
            return RedirectToAction("Confirmation", "Orders", new { groupNumber = confirmation.GroupNumber });
        }

        await orderService.MarkGroupPaymentFailedAsync(confirmation.GroupNumber);
        TempData["Message"] = confirmation.ErrorMessage ?? "Ödeme başarısız oldu. Siparişlerim sayfasından tekrar deneyebilirsiniz.";
        return RedirectToAction("Index", "Orders");
    }
}
