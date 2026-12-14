using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OrderPay.Web.Infrastructure;
using OrderPay.Web.Services.Api;
using OrderPay.Web.Services.Session;

// Form'lardan gelen ondalık sayılar (ör. 1899.90) makinenin diline göre farklı okunmasın diye
// model binding sabit kültürle çalışıyor. Ekranda para Format.Money ile Türkçe gösteriliyor.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add<ApiErrorFilter>();
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); // Tüm POST'larda CSRF koruması

    // Sayı kutusuna harf yazılınca çıkan hazır mesajlar İngilizce; Türkçeleri:
    var messages = o.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(field => $"{field} sayı olmalı.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"{field} için geçersiz değer: {value}");
    messages.SetValueMustNotBeNullAccessor(_ => "Bu alan boş bırakılamaz.");
    messages.SetValueIsInvalidAccessor(value => $"Geçersiz değer: {value}");
});

builder.Services.AddHttpContextAccessor();

// --- OrderPay API istemcisi (IHttpClientFactory + typed client) ---
builder.Services.Configure<OrderPayApiOptions>(builder.Configuration.GetSection(OrderPayApiOptions.SectionName));
builder.Services.AddTransient<BearerTokenHandler>();
builder.Services
    .AddHttpClient<IOrderPayApiClient, OrderPayApiClient>((sp, client) =>
    {
        var options = sp.GetRequiredService<IOptions<OrderPayApiOptions>>().Value;
        client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    })
    .AddHttpMessageHandler<BearerTokenHandler>();

// --- Sepet için session ---
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(2);
    o.Cookie.Name = "OrderPay.Session";
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<MyOrdersService>();

// --- Üyelik: token'lar şifreli cookie'de durur, süresi dolan access token UserSession'da yenilenir ---
builder.Services.AddMemoryCache();
builder.Services.AddScoped<UserSession>();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/hata/403";
        o.Cookie.Name = "OrderPay.Auth";
        o.Cookie.HttpOnly = true;
        o.SlidingExpiration = false; // Süreyi refresh token belirliyor.
        o.EventsType = typeof(UserSession);
    });
builder.Services.AddAuthorization();

// --- Giriş, kayıt ve ödeme denemelerine IP başına dakikalık sınır ---
// Canlıda proxy arkasında çalışırken gerçek IP için UseForwardedHeaders gerekir.
var sensitivePerMinute = builder.Configuration.GetValue("RateLimit:SensitivePerMinute", 10);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(RateLimits.Sensitive, http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = sensitivePerMinute, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStatusCodePagesWithReExecute("/hata/{0}");
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
