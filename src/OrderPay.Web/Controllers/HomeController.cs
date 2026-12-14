using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Controllers;

public class HomeController : Controller
{
    private readonly IOrderPayApiClient _api;

    public HomeController(IOrderPayApiClient api) => _api = api;

    // Vitrin: arama, kategori ve sıralama adres çubuğunda durur; sonuç sayfası paylaşılabilir ve geri tuşu çalışır.
    public async Task<IActionResult> Index(string? search, string? category, ProductSort sort, CancellationToken ct)
    {
        var products = _api.SearchProductsAsync(search, category, sort, ct);
        var categories = _api.GetCategoriesAsync(ct);
        await Task.WhenAll(products, categories);

        return View(new CatalogViewModel
        {
            Products = await products,
            Categories = await categories,
            Search = search,
            Category = category,
            Sort = sort
        });
    }

    [HttpGet("urun/{id:int}")]
    public async Task<IActionResult> Product(int id, CancellationToken ct)
    {
        var product = await _api.GetProductAsync(id, ct);
        if (product is null)
            return NotFound();

        var sameCategory = await _api.SearchProductsAsync(null, product.Category, ProductSort.Name, ct);
        return View(new ProductDetailViewModel
        {
            Product = product,
            Related = sameCategory.Where(p => p.Id != product.Id).Take(4).ToList()
        });
    }

    // Boş 404 sayfası yerine mağaza tasarımıyla hata sayfası (Program.cs: UseStatusCodePagesWithReExecute).
    [Route("hata/{code:int}")]
    [IgnoreAntiforgeryToken] // Hatalı bir POST da bu sayfaya düşebilir; burada hiçbir işlem yapılmıyor.
    public IActionResult Status(int code) => View(code);

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
