using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrderPay.Web.Infrastructure;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;
using OrderPay.Web.Services.Session;

namespace OrderPay.Web.Controllers;

/// <summary>
/// Ödeme akışı iki adım:
/// 1) Sepetten sipariş oluştur (POST /api/orders). Fiyatı API veritabanından hesaplar.
/// 2) Siparişi öde (POST /api/orders/{id}/payments + Idempotency-Key).
/// Ayrı adımlar sayesinde kart reddedilirse sipariş kaybolmaz, kullanıcı başka kartla tekrar dener.
/// </summary>
public class CheckoutController : Controller
{
    private readonly CartService _cart;
    private readonly MyOrdersService _myOrders;
    private readonly IOrderPayApiClient _api;

    public CheckoutController(CartService cart, MyOrdersService myOrders, IOrderPayApiClient api)
    {
        _cart = cart;
        _myOrders = myOrders;
        _api = api;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var cart = await CartController.BuildCartAsync(_cart, _api, ct);
        if (NeedsAttention(cart))
            return RedirectToAction("Index", "Cart");

        return View(new CheckoutViewModel { Cart = cart, Form = await PrefillAsync(ct) });
    }

    [HttpPost]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] CheckoutForm form, CancellationToken ct)
    {
        var cart = await CartController.BuildCartAsync(_cart, _api, ct);
        if (NeedsAttention(cart))
            return RedirectToAction("Index", "Cart");

        if (!ModelState.IsValid)
            return View(new CheckoutViewModel { Cart = cart, Form = form });

        try
        {
            var items = cart.Lines.Select(l => new OrderItemRequest(l.ProductId, l.Quantity)).ToList();
            var order = await _api.CreateOrderAsync(new CreateOrderRequest(form.CustomerEmail, items,
                new ShippingAddressDto(form.FullName, form.Phone, form.City, form.District, form.AddressLine), cart.CouponCode), ct);

            _myOrders.Remember(order.Id, order.AccessKey);
            _cart.Clear();
            return RedirectToAction(nameof(Pay), new { id = order.Id });
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            // Ör. stok yetersiz: API'nin mesajını formda gösteriyoruz.
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(new CheckoutViewModel { Cart = cart, Form = form });
        }
    }

    public async Task<IActionResult> Pay(int id, CancellationToken ct)
    {
        var order = await GetMyOrderAsync(id, ct);
        if (order is null)
            return NotFound();
        if (!order.CanPay)
            return RedirectToAction("Details", "Order", new { id });

        return View(new PaymentViewModel { Order = order, Form = new PaymentForm { IdempotencyKey = NewKey() } });
    }

    [HttpPost]
    [EnableRateLimiting(RateLimits.Sensitive)]
    public async Task<IActionResult> Pay(int id, [Bind(Prefix = "Form")] PaymentForm form, CancellationToken ct)
    {
        var order = await GetMyOrderAsync(id, ct);
        if (order is null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(new PaymentViewModel { Order = order, Form = form });

        var stillProcessing = false;
        try
        {
            var request = new PayOrderRequest(form.CardHolderName, form.CardNumber, form.ExpireMonth, form.ExpireYear, form.Cvc);
            var result = await _api.PayOrderAsync(id, request, form.IdempotencyKey, _myOrders.KeyOf(id), ct);

            if (result.IsSuccess)
                return RedirectToAction(nameof(Success), new { id });

            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Ödeme reddedildi.");
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            stillProcessing = ex.StatusCode == HttpStatusCode.Conflict;
        }

        // Çift tıklamada iki istek aynı anda gidebilir; tarayıcı ikincinin cevabını gösterir.
        // API ikinci isteğe "ilki hâlâ işleniyor" (409) der. Bu durumda ilk isteğin bitmesini kısa süre bekliyoruz;
        // sipariş ödendiyse kullanıcı hata yerine başarı sayfasını görür.
        var fresh = await WaitForPaymentAsync(id, order, stillProcessing, ct);
        if (fresh.Status == OrderStatus.Paid)
            return RedirectToAction(nameof(Success), new { id });

        // Reddedilen denemenin anahtarı API'de "kullanıldı" olarak kayıtlı; yeni deneme için yeni anahtar.
        // Kart numarası ve CVC sayfaya geri basılmaz.
        ModelState.Remove("Form.IdempotencyKey");
        ModelState.Remove("Form.CardNumber");
        ModelState.Remove("Form.Cvc");
        form.IdempotencyKey = NewKey();
        form.CardNumber = string.Empty;
        form.Cvc = string.Empty;

        return View(new PaymentViewModel { Order = fresh, Form = form });
    }

    public async Task<IActionResult> Success(int id, CancellationToken ct)
    {
        var order = await GetMyOrderAsync(id, ct);
        if (order is null)
            return NotFound();
        if (order.Status != OrderStatus.Paid)
            return RedirectToAction("Details", "Order", new { id });

        return View(order);
    }

    /// <summary>Üye adresini her seferinde yeniden yazmasın: son siparişindeki adres hazır gelir.</summary>
    private async Task<CheckoutForm> PrefillAsync(CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated != true)
            return new CheckoutForm();

        var last = (await _api.GetMyOrdersAsync(page: 1, pageSize: 1, ct)).FirstOrDefault()?.ShippingAddress;
        return new CheckoutForm
        {
            CustomerEmail = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            FullName = last?.FullName ?? User.Identity.Name ?? string.Empty,
            Phone = last?.Phone ?? string.Empty,
            City = last?.City ?? string.Empty,
            District = last?.District ?? string.Empty,
            AddressLine = last?.AddressLine ?? string.Empty
        };
    }

    private async Task<OrderDto> WaitForPaymentAsync(int id, OrderDto order, bool stillProcessing, CancellationToken ct)
    {
        var attempts = stillProcessing ? 10 : 1;
        for (var i = 0; i < attempts; i++)
        {
            if (i > 0)
                await Task.Delay(TimeSpan.FromMilliseconds(300), ct);

            order = await GetMyOrderAsync(id, ct) ?? order;
            if (order.Status == OrderStatus.Paid)
                break;
        }
        return order;
    }

    private Task<OrderDto?> GetMyOrderAsync(int id, CancellationToken ct) =>
        _api.GetOrderAsync(id, _myOrders.KeyOf(id), ct);

    /// <summary>Sepet müşterinin gördüğünden farklıysa sipariş oluşturmadan önce sepete döndürürüz.</summary>
    private bool NeedsAttention(CartViewModel cart)
    {
        if (cart.HasRemovedItems)
            TempData["Warning"] = CartController.RemovedMessage;
        else if (cart.CouponWarning is not null)
            TempData["Warning"] = cart.CouponWarning;
        return cart.IsEmpty || cart.HasRemovedItems || cart.CouponWarning is not null || cart.HasStockProblem;
    }

    private static string NewKey() => Guid.NewGuid().ToString("N");
}
