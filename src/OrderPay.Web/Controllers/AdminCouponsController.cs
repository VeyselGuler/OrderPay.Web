using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Controllers;

[Authorize(Roles = "Admin")]
[Route("Admin/Coupons")]
public class AdminCouponsController : Controller
{
    private readonly IOrderPayApiClient _api;

    public AdminCouponsController(IOrderPayApiClient api) => _api = api;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) => View(new AdminCouponsViewModel
    {
        Coupons = await _api.GetCouponsAsync(ct),
        Commissions = await _api.GetCommissionsAsync(ct)
    });

    [HttpGet("New")]
    public IActionResult New() => View(new CouponForm());

    [HttpPost("New")]
    public async Task<IActionResult> New(CouponForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(form);

        try
        {
            await _api.CreateCouponAsync(new CreateCouponRequest(
                form.Code, form.DiscountType, form.Value, form.MinOrderTotal, form.MaxUses,
                // "Son gün" dahil: kupon ertesi günün başında biter.
                form.LastDay is { } day ? DateTime.SpecifyKind(day.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime() : null,
                form.PartnerName, form.CommissionRate ?? 0), ct);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(form);
        }

        TempData["Success"] = "Kupon oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, bool isActive, CancellationToken ct)
    {
        await _api.SetCouponActiveAsync(id, isActive, ct);
        TempData["Success"] = isActive ? "Kupon açıldı." : "Kupon kapatıldı.";
        return RedirectToAction(nameof(Index));
    }
}
