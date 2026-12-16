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

    /// <summary>Özet: son 7, 30 veya 90 günün satışları ve bugün yapılması gerekenler.</summary>
    public async Task<IActionResult> Index(int days = 30, CancellationToken ct = default)
    {
        days = days is 7 or 30 or 90 ? days : 30;
        return View(await _api.GetDashboardAsync(days, ct));
    }

    public async Task<IActionResult> Orders(
        OrderStatus? status, bool refundPending = false, int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        return View(new AdminOrdersViewModel
        {
            Orders = await _api.GetOrdersAsync(page, PageSize, status, refundPending, ct),
            Status = status,
            RefundPending = refundPending,
            Page = page,
            PageSize = PageSize
        });
    }

    public async Task<IActionResult> Order(int id, CancellationToken ct) =>
        await _api.GetOrderAsync(id, orderKey: null, ct) is { } order ? View(order) : NotFound();

    [HttpPost]
    public Task<IActionResult> Prepare(int id, CancellationToken ct) =>
        OrderStepAsync(id, "Sipariş hazırlanıyor olarak işaretlendi.", () => _api.PrepareOrderAsync(id, ct));

    [HttpPost]
    public Task<IActionResult> Ship(int id, string? carrier, string? trackingNumber, CancellationToken ct) =>
        OrderStepAsync(id, "Sipariş kargoya verildi.",
            () => _api.ShipOrderAsync(id, new ShipOrderRequest(carrier ?? "", trackingNumber ?? ""), ct));

    [HttpPost]
    public Task<IActionResult> Deliver(int id, CancellationToken ct) =>
        OrderStepAsync(id, "Sipariş teslim edildi.", () => _api.DeliverOrderAsync(id, ct));

    [HttpPost]
    public Task<IActionResult> CancelOrder(int id, string? reason, CancellationToken ct) =>
        OrderStepAsync(id, "Sipariş iptal edildi.", () => _api.CancelOrderAsync(id, reason, orderKey: null, ct));

    [HttpPost]
    public Task<IActionResult> DecideReturn(int id, bool approve, bool restock, string? note, CancellationToken ct) =>
        OrderStepAsync(id, approve ? "İade onaylandı." : "İade isteği reddedildi.",
            () => _api.DecideReturnAsync(id, new ReturnDecisionRequest(approve, restock, note), ct));

    [HttpPost]
    public Task<IActionResult> RetryRefund(int id, CancellationToken ct) =>
        OrderStepAsync(id, "Para iadesi tamamlandı.", () => _api.RetryRefundAsync(id, ct));

    /// <summary>Adımı çalıştırır, sonucu mesaj olarak gösterip sipariş sayfasına döner.</summary>
    private async Task<IActionResult> OrderStepAsync(int id, string success, Func<Task<OrderDto>> step)
    {
        try
        {
            var order = await step();
            if (order.IsRefundPending)
                TempData["Warning"] = "Ödeme sağlayıcısı para iadesini henüz onaylamadı. Bu sayfadan tekrar deneyebilirsin.";
            else
                TempData["Success"] = success;
        }
        catch (ApiException ex) when (ex.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            TempData["Warning"] = ex.Message; // Ör. müşteri bu sırada siparişi iptal etti
        }
        return RedirectToAction(nameof(Order), new { id });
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
