using Microsoft.AspNetCore.Mvc;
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

    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await BuildCartAsync(_cart, _api, ct));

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
        _cart.SetQuantity(productId, quantity);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Remove(int productId)
    {
        _cart.Remove(productId);
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Session'daki "ürünId → adet" bilgisini API'deki güncel ürünlerle birleştirir.
    /// Satıştan kalkan ürünler sepetten sessizce düşülür.
    /// </summary>
    internal static async Task<CartViewModel> BuildCartAsync(CartService cart, IOrderPayApiClient api, CancellationToken ct)
    {
        var items = cart.GetItems();
        if (items.Count == 0)
            return new CartViewModel();

        var products = (await api.GetProductsAsync(ct)).ToDictionary(p => p.Id);
        var lines = new List<CartLine>();

        foreach (var (productId, quantity) in items)
        {
            if (products.TryGetValue(productId, out var p))
                lines.Add(new CartLine(p.Id, p.Name, p.Price, quantity, p.Stock));
            else
                cart.Remove(productId);
        }

        return new CartViewModel { Lines = lines };
    }
}
