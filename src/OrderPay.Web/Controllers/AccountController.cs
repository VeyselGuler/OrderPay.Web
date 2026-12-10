using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Controllers;

public class AccountController : Controller
{
    private readonly IOrderPayApiClient _api;

    public AccountController(IOrderPayApiClient api) => _api = api;

    public IActionResult Login(string? returnUrl = null, bool expired = false)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (expired)
            ViewData["Info"] = "Oturum süren doldu, tekrar giriş yap.";
        return View(new LoginForm());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form, string? returnUrl, CancellationToken ct)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(form);

        // Kimlik doğrulamayı web uygulaması değil API yapar; biz sadece dönen JWT'yi saklarız.
        var login = await _api.LoginAsync(form.Username, form.Password, ct);
        if (login is null)
        {
            ModelState.AddModelError(string.Empty, "Kullanıcı adı veya şifre hatalı.");
            return View(form);
        }

        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, form.Username),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim(BearerTokenHandler.AccessTokenClaim, login.AccessToken)
        }, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                // Cookie, JWT ile aynı anda ölür.
                ExpiresUtc = DateTime.SpecifyKind(login.ExpiresAt, DateTimeKind.Utc),
                IsPersistent = false
            });

        // Open redirect'e karşı sadece site içi adreslere dön.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction("Orders", "Admin");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }
}
