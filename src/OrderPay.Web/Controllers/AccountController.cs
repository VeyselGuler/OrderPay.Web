using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrderPay.Web.Infrastructure;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Controllers;

public class AccountController : Controller
{
    private const int PageSize = 10;
    private readonly IOrderPayApiClient _api;
    private readonly ILogger<AccountController> _logger;

    public AccountController(IOrderPayApiClient api, ILogger<AccountController> logger)
    {
        _api = api;
        _logger = logger;
    }

    public IActionResult Login(string? returnUrl = null, bool expired = false)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectAfterLogin(returnUrl, User.IsInRole("Admin"));

        ViewData["ReturnUrl"] = returnUrl;
        if (expired)
            ViewData["Info"] = "Oturum süren doldu, tekrar giriş yap.";
        return View(new LoginForm());
    }

    [HttpPost]
    [EnableRateLimiting(RateLimits.Sensitive)]
    public async Task<IActionResult> Login(LoginForm form, string? returnUrl, CancellationToken ct)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(form);

        // Kimlik doğrulamayı web uygulaması değil API yapar; biz sadece dönen token'ları saklarız.
        var session = await _api.LoginAsync(form.Email, form.Password, ct);
        if (session is null)
        {
            ModelState.AddModelError(string.Empty,
                "E-posta veya şifre hatalı. Üst üste 5 hatalı denemede hesap 15 dakika kilitlenir.");
            return View(form);
        }

        await UserSession.SignInAsync(HttpContext, session, form.RememberMe);
        return RedirectAfterLogin(returnUrl, session.User.Role == "Admin");
    }

    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectAfterLogin(returnUrl, User.IsInRole("Admin"));

        ViewData["ReturnUrl"] = returnUrl;
        return View(new RegisterForm());
    }

    [HttpPost]
    [EnableRateLimiting(RateLimits.Sensitive)]
    public async Task<IActionResult> Register(RegisterForm form, string? returnUrl, CancellationToken ct)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
            return View(form);

        try
        {
            var session = await _api.RegisterAsync(new RegisterRequest(form.FullName, form.Email, form.Password), ct);
            await UserSession.SignInAsync(HttpContext, session, rememberMe: false);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError(string.Empty, ex.Message); // Ör. e-posta zaten kayıtlı
            return View(form);
        }

        TempData["Success"] = "Hesabın açıldı, hoş geldin!";
        return RedirectAfterLogin(returnUrl, isAdmin: false);
    }

    public IActionResult ForgotPassword() => View(new ForgotPasswordForm());

    [HttpPost]
    [EnableRateLimiting(RateLimits.Sensitive)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(form);

        await _api.RequestPasswordResetAsync(form.Email, ct);
        // Kayıtlı olsun olmasın aynı mesaj: bu sayfa "bu e-posta üye mi?" sorusuna cevap vermemeli.
        TempData["Success"] = "Bu e-posta kayıtlıysa şifre sıfırlama bağlantısı gönderdik. Gelen kutunu (ve spam klasörünü) kontrol et.";
        return RedirectToAction(nameof(Login));
    }

    public IActionResult ResetPassword(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return RedirectToAction(nameof(ForgotPassword));

        // Token adres çubuğunda. Bu sayfadan başka siteye giden isteklerde Referer ile sızmasın.
        Response.Headers["Referrer-Policy"] = "no-referrer";
        return View(new ResetPasswordForm { Token = token });
    }

    [HttpPost]
    [EnableRateLimiting(RateLimits.Sensitive)]
    public async Task<IActionResult> ResetPassword(ResetPasswordForm form, CancellationToken ct)
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (!ModelState.IsValid)
            return View(form);

        try
        {
            await _api.ResetPasswordAsync(form.Token, form.Password, ct);
        }
        catch (ApiException ex) when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError(string.Empty, ex.Message); // Ör. bağlantının süresi dolmuş
            return View(form);
        }

        // Açık bir oturum varsa onun da token'ı artık geçersiz; temiz bir girişle başlasın.
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Şifren değişti. Yeni şifrenle giriş yapabilirsin.";
        return RedirectToAction(nameof(Login));
    }

    [Authorize]
    public async Task<IActionResult> Orders(int page = 1, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        var orders = await _api.GetMyOrdersAsync(page, PageSize, ct);
        return View(new MyOrdersViewModel { Orders = orders, Page = page, PageSize = PageSize });
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        // Cookie'yi silmek yetmez: kopyalanmış bir cookie çalışmaya devam ederdi. Refresh token API'de de iptal edilir.
        if (UserSession.RefreshTokenOf(User) is { } refreshToken)
        {
            try
            {
                await _api.LogoutAsync(refreshToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or ApiException)
            {
                _logger.LogWarning("Çıkışta refresh token iptal edilemedi: {Message}", ex.Message);
            }
        }

        // Ortak bilgisayarda sonraki kişi sepeti ve misafir siparişlerini görmesin.
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private IActionResult RedirectAfterLogin(string? returnUrl, bool isAdmin)
    {
        // Open redirect'e karşı sadece site içi adreslere dön.
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return isAdmin ? RedirectToAction("Index", "Admin") : RedirectToAction("Index", "Home");
    }
}
