using System.Net;
using Microsoft.AspNetCore.Mvc;
using OrderPay.Web.Services.Api;
using OrderPay.Web.Services.Session;

namespace OrderPay.Web.Controllers;

/// <summary>
/// Müşterinin sipariş detayı, iptali ve iade isteği. Üye giriş bilgisiyle, misafir session'daki anahtarla erişir;
/// siparişin kime ait olduğuna ve neye izin verildiğine API karar verir.
/// </summary>
[Route("siparis/{id:int}")]
public class OrderController : Controller
{
    private readonly IOrderPayApiClient _api;
    private readonly MyOrdersService _myOrders;

    public OrderController(IOrderPayApiClient api, MyOrdersService myOrders)
    {
        _api = api;
        _myOrders = myOrders;
    }

    /// <summary>
    /// anahtar: e-postadaki bağlantıyla gelen misafir başka bir tarayıcıda da siparişini açabilsin.
    /// Anahtar session'a alınıp adres temizlenir; geçmişte ve paylaşılan ekran görüntülerinde kalmasın.
    /// </summary>
    [HttpGet("")]
    public async Task<IActionResult> Details(int id, string? anahtar, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(anahtar))
        {
            if (anahtar.Length <= 64 && await _api.GetOrderAsync(id, anahtar, ct) is not null)
                _myOrders.Remember(id, anahtar);
            return RedirectToAction(nameof(Details), new { id });
        }

        return await _api.GetOrderAsync(id, _myOrders.KeyOf(id), ct) is { } order ? View(order) : NotFound();
    }

    [HttpPost("iptal")]
    public Task<IActionResult> Cancel(int id, string? reason, CancellationToken ct) => RunAsync(id, async () =>
    {
        var order = await _api.CancelOrderAsync(id, reason, _myOrders.KeyOf(id), ct);
        return order.IsRefundPending ? "Siparişin iptal edildi. Para iaden işleme alındı."
            : order.PaidAt is not null ? "Siparişin iptal edildi, paran iade edildi."
            : "Siparişin iptal edildi.";
    });

    [HttpPost("iade")]
    public Task<IActionResult> Return(int id, string? reason, CancellationToken ct) => RunAsync(id, async () =>
    {
        await _api.RequestReturnAsync(id, reason, _myOrders.KeyOf(id), ct);
        return "İade isteğin alındı. Mağaza onayladığında paran iade edilecek.";
    });

    private async Task<IActionResult> RunAsync(int id, Func<Task<string>> step)
    {
        try
        {
            TempData["Success"] = await step();
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            TempData["Warning"] = ex.Message; // Ör. bu sırada mağaza siparişi hazırlamaya başladı
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return NotFound();
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
