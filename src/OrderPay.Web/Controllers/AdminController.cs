using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const int PageSize = 20;
    private readonly IOrderPayApiClient _api;

    public AdminController(IOrderPayApiClient api) => _api = api;

    public async Task<IActionResult> Orders(int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        var orders = await _api.GetOrdersAsync(page, PageSize, ct);
        return View(new AdminOrdersViewModel { Orders = orders, Page = page, PageSize = PageSize });
    }

    public async Task<IActionResult> Products(CancellationToken ct) =>
        View(new AdminProductsViewModel { Products = await _api.GetProductsAsync(ct) });

    [HttpPost]
    public async Task<IActionResult> Products([Bind(Prefix = "Form")] ProductForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(new AdminProductsViewModel { Products = await _api.GetProductsAsync(ct), Form = form });

        try
        {
            var created = await _api.CreateProductAsync(new CreateProductRequest(
                form.Name.Trim(), form.Price, form.Stock, form.Description, form.Category, form.ImageUrl), ct);
            TempData["Success"] = $"\"{created.Name}\" eklendi.";
            return RedirectToAction(nameof(Products)); // Post/Redirect/Get: sayfa yenilenince ürün tekrar eklenmez.
        }
        catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(new AdminProductsViewModel { Products = await _api.GetProductsAsync(ct), Form = form });
        }
    }
}
