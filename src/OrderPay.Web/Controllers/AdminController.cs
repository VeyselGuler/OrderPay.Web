using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderPay.Web.Infrastructure;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const int PageSize = 20;
    private const int MaxImageBytes = 2 * 1024 * 1024; // API ile aynı sınır
    private readonly IOrderPayApiClient _api;

    public AdminController(IOrderPayApiClient api) => _api = api;

    public IActionResult Index() => RedirectToAction(nameof(Orders));

    public async Task<IActionResult> Orders(int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        var orders = await _api.GetOrdersAsync(page, PageSize, ct);
        return View(new AdminOrdersViewModel { Orders = orders, Page = page, PageSize = PageSize });
    }

    public async Task<IActionResult> Products(ProductFilter filter, CancellationToken ct) =>
        View(new AdminProductsViewModel { All = await _api.GetAdminProductsAsync(ct), Filter = filter });

    public Task<IActionResult> NewProduct(CancellationToken ct) => ProductFormAsync(null, new ProductForm(), ct);

    [HttpPost]
    public async Task<IActionResult> NewProduct([Bind(Prefix = "Form")] ProductForm form, CancellationToken ct)
    {
        ValidateImage(form);
        if (!ModelState.IsValid)
            return await ProductFormAsync(null, form, ct);

        ProductDto created;
        try
        {
            created = await _api.CreateProductAsync(new CreateProductRequest(
                form.Name.Trim(), form.Price, form.Stock, form.Description, form.Category, ImageUrl: null), ct);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return await ProductFormAsync(null, form, ct);
        }

        return await UploadImageAndFinishAsync(created.Id, form.Image, $"\"{created.Name}\" eklendi.", ct);
    }

    public async Task<IActionResult> EditProduct(int id, CancellationToken ct)
    {
        var p = await _api.GetAdminProductAsync(id, ct);
        if (p is null)
            return NotFound();

        return await ProductFormAsync(id, new ProductForm
        {
            Name = p.Name,
            Category = p.Category,
            Description = p.Description,
            Price = p.Price,
            Stock = p.Stock,
            IsActive = p.IsActive,
            ImageUrl = p.ImageUrl,
            Version = p.Version
        }, ct);
    }

    [HttpPost]
    public async Task<IActionResult> EditProduct(int id, [Bind(Prefix = "Form")] ProductForm form, CancellationToken ct)
    {
        ValidateImage(form);
        if (!ModelState.IsValid)
            return await ProductFormAsync(id, form, ct);

        try
        {
            await _api.UpdateProductAsync(id, new UpdateProductRequest(
                form.Name.Trim(), form.Price, form.Stock, form.Description, form.Category,
                form.RemoveImage ? null : form.ImageUrl, form.IsActive, form.Version ?? string.Empty), ct);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return await ProductFormAsync(id, form, ct);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
        {
            return await ShowConflictAsync(id, form, ct);
        }

        return await UploadImageAndFinishAsync(id, form.Image, $"\"{form.Name.Trim()}\" güncellendi.", ct);
    }

    /// <summary>
    /// Admin düzenlerken ürün değişmiş (satış oldu ya da başka admin kaydetti). Yazdıkları kaybolmaz; güncel
    /// değerleri gösterip yeni sürümü forma koyuyoruz. Tekrar kaydederse bu artık bilinçli bir karardır.
    /// </summary>
    private async Task<IActionResult> ShowConflictAsync(int id, ProductForm form, CancellationToken ct)
    {
        var current = await _api.GetAdminProductAsync(id, ct);
        if (current is null)
            return NotFound();

        // Tag helper'lar modeldeki değerden önce ModelState'e bakar; silinmezse eski sürüm tekrar gönderilir.
        ModelState.Remove("Form.Version");
        ModelState.Remove("Form.ImageUrl");
        form.Version = current.Version;
        form.ImageUrl = current.ImageUrl;

        ModelState.AddModelError(string.Empty,
            $"Sen düzenlerken bu ürün değişti. Şu anki fiyat {Format.Money(current.Price)}, stok {current.Stock}, " +
            $"{(current.IsActive ? "satışta" : "satışta değil")}. Aşağıdaki değerleri kontrol edip tekrar kaydet.");
        return await ProductFormAsync(id, form, ct);
    }

    private async Task<IActionResult> UploadImageAndFinishAsync(int id, IFormFile? image, string success, CancellationToken ct)
    {
        if (image is not null)
        {
            try
            {
                await using var stream = image.OpenReadStream();
                await _api.UploadProductImageAsync(id, stream, ct);
            }
            catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
            {
                // Ürün kaydedildi, sadece görsel yüklenemedi: ikisini ayrı söyle ki ürün ikinci kez eklenmesin.
                TempData["Warning"] = $"Ürün kaydedildi ama görsel yüklenemedi: {ex.Message}";
                return RedirectToAction(nameof(EditProduct), new { id });
            }
        }

        TempData["Success"] = success;
        return RedirectToAction(nameof(Products)); // Post/Redirect/Get: sayfa yenilenince işlem tekrarlanmaz.
    }

    private void ValidateImage(ProductForm form)
    {
        if (form.Image?.Length > MaxImageBytes)
            ModelState.AddModelError("Form.Image", "Görsel en fazla 2 MB olabilir.");
    }

    private async Task<IActionResult> ProductFormAsync(int? id, ProductForm form, CancellationToken ct)
    {
        var products = await _api.GetAdminProductsAsync(ct);
        return View("ProductForm", new ProductEditViewModel
        {
            Id = id,
            Form = form,
            Categories = products.Select(p => p.Category).Distinct().ToList()
        });
    }
}
