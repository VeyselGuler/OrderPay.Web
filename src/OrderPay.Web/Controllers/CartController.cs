using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrderPay.Web.Infrastructure;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;
using OrderPay.Web.Services.Session;

namespace OrderPay.Web.Controllers;

public class CartController : Controller
{
    private readonly CartService _cart;
    private readonly IOrderPayApiClient _api;

    public CartController(CartService cart, IOrderPayApiClient api)
    {
        _cart = cart;
        _api = api;
    }

    internal const string RemovedMessage = "Sepetindeki bazı ürünler artık satışta değil, sepetten çıkarıldı.";

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var cart = await BuildCartAsync(_cart, _api, ct);
        if (cart.HasRemovedItems)
            TempData["Warning"] = RemovedMessage;
        else if (cart.CouponWarning is not null)
            TempData["Warning"] = cart.CouponWarning;
        return View(cart);
    }

    [HttpPost]
    public IActionResult Add(int productId, int quantity = 1, string? returnUrl = null)
    {
        _cart.Add(productId, Math.Max(quantity, 1));
        TempData["Success"] = "Ürün sepete eklendi.";

        // Müşteri kaldığı yerde (arama sonucu, ürün sayfası) kalsın; sadece site içi adrese dönülür.
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public IActionResult Update(int productId, int quantity)
    {
        // Kutu boş bırakılırsa quantity 0 gelir; bunu "sil" sanıp ürünü sepetten atmayalım.
        if (ModelState.IsValid)
            _cart.SetQuantity(productId, quantity);
        else
            TempData["Warning"] = "Adet için bir sayı yaz. Ürünü çıkarmak istersen Sil'e bas.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Remove(int productId)
    {
        _cart.Remove(productId);
        return RedirectToAction(nameof(Index));
    }

    // Kod deneyerek kupon bulmaya karşı dakikalık sınır.
    [HttpPost]
    [EnableRateLimiting(RateLimits.Sensitive)]
    public async Task<IActionResult> ApplyCoupon(string? code, CancellationToken ct)
    {
        _cart.CouponCode = code;
        if (_cart.CouponCode is null)
            TempData["Warning"] = "Kupon kodunu yaz.";
        else if ((await BuildCartAsync(_cart, _api, ct)) is { CouponWarning: { } warning })
            TempData["Warning"] = warning;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult RemoveCoupon()
    {
        _cart.CouponCode = null;
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Session'daki "ürünId → adet" bilgisini API'deki güncel ürünlerle birleştirir.
    /// Satıştan kalkan ürünler sepetten düşülür ve HasRemovedItems ile bildirilir.
    /// </summary>
    internal static async Task<CartViewModel> BuildCartAsync(CartService cart, IOrderPayApiClient api, CancellationToken ct)
    {
        var items = cart.GetItems();
        if (items.Count == 0)
            return new CartViewModel();

        var products = (await api.GetProductsAsync(ct)).ToDictionary(p => p.Id);
        var lines = new List<CartLine>();
        var removed = false;

        foreach (var (productId, quantity) in items)
        {
            if (products.TryGetValue(productId, out var p))
                lines.Add(new CartLine(p.Id, p.Name, p.Price, quantity, p.Stock));
            else
            {
                cart.Remove(productId);
                removed = true;
            }
        }

        var (coupon, warning) = await CheckCouponAsync(cart, api, lines.Sum(l => l.LineTotal), ct);
        return new CartViewModel
        {
            Lines = lines,
            HasRemovedItems = removed,
            CouponCode = coupon?.Code,
            Discount = coupon?.Discount ?? 0,
            CouponWarning = warning
        };
    }

    /// <summary>Kupon artık geçerli değilse (süresi doldu, sepet küçüldü) sepetten çıkarılır ve nedeni gösterilir.</summary>
    private static async Task<(CouponQuoteDto? Coupon, string? Warning)> CheckCouponAsync(
        CartService cart, IOrderPayApiClient api, decimal subtotal, CancellationToken ct)
    {
        if (cart.CouponCode is not { } code || subtotal == 0)
            return (null, null);

        try
        {
            return (await api.GetCouponQuoteAsync(code, subtotal, ct), null);
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound)
        {
            cart.CouponCode = null;
            return (null, ex.StatusCode == HttpStatusCode.BadRequest ? ex.Message : "Bu kupon kodu geçerli değil.");
        }
    }
}
