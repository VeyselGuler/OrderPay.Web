using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Controllers;

public class HomeController : Controller
{
    private readonly IOrderPayApiClient _api;

    public HomeController(IOrderPayApiClient api) => _api = api;

    // Ürün listesi (vitrin)
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var products = await _api.GetProductsAsync(ct);
        return View(products);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
