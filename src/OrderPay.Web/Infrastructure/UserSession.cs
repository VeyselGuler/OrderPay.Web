using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Infrastructure;

/// <summary>
/// Oturum cookie'si. API'nin verdiği access ve refresh token şifreli, HttpOnly cookie'de durur; JavaScript göremez.
/// Access token dolmak üzereyse istek controller'a ulaşmadan yenilenir, kullanıcı fark etmez.
/// </summary>
public class UserSession : CookieAuthenticationEvents
{
    private const string RefreshTokenClaim = "refresh_token";
    private const string AccessExpiresClaim = "access_expires";
    private static readonly TimeSpan RefreshBefore = TimeSpan.FromMinutes(1);

    private readonly IOrderPayApiClient _api;
    private readonly IMemoryCache _cache;
    private readonly ILogger<UserSession> _logger;

    public UserSession(IOrderPayApiClient api, IMemoryCache cache, ILogger<UserSession> logger)
    {
        _api = api;
        _cache = cache;
        _logger = logger;
    }

    public static Task SignInAsync(HttpContext http, AuthResponse session, bool rememberMe) =>
        http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, CreatePrincipal(session),
            new AuthenticationProperties { IsPersistent = rememberMe, ExpiresUtc = Utc(session.RefreshTokenExpiresAt) });

    public static string? RefreshTokenOf(ClaimsPrincipal user) => user.FindFirstValue(RefreshTokenClaim);

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var refreshToken = context.Principal?.FindFirstValue(RefreshTokenClaim);
        if (refreshToken is null ||
            !DateTime.TryParse(context.Principal!.FindFirstValue(AccessExpiresClaim), CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var expires))
        {
            await EndAsync(context); // Üyelikten önceki sürümün cookie'si
            return;
        }

        if (expires - DateTime.UtcNow > RefreshBefore)
            return;

        AuthResponse? session;
        try
        {
            session = await RefreshOnceAsync(refreshToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or ApiException)
        {
            // API'ye geçici olarak ulaşılamıyor: oturumu silme, sonraki istekte tekrar denenir.
            _logger.LogWarning("Oturum yenilenemedi: {Message}", ex.Message);
            return;
        }

        if (session is null)
        {
            await EndAsync(context);
            return;
        }

        context.ReplacePrincipal(CreatePrincipal(session));
        context.Properties.ExpiresUtc = Utc(session.RefreshTokenExpiresAt);
        context.ShouldRenew = true;
    }

    /// <summary>
    /// Refresh token tek kullanımlık. Kullanıcı iki sekme açarsa ikisi de aynı token'la yenilemek ister ve API ikinciyi
    /// hırsızlık sanıp oturumu kapatır. Bu yüzden aynı token için tek istek atılır, sonucu kısa süre paylaşılır.
    /// (Mağaza birden fazla sunucuda çalışırsa bu önbellek Redis'e taşınmalı.)
    /// </summary>
    private async Task<AuthResponse?> RefreshOnceAsync(string refreshToken)
    {
        var key = "refresh:" + refreshToken;
        Lazy<Task<AuthResponse?>> refresh;
        lock (_cache)
        {
            refresh = _cache.GetOrCreate(key, e =>
            {
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
                // İstek iptal edilse de yenileme tamamlansın diye CancellationToken verilmiyor.
                return new Lazy<Task<AuthResponse?>>(() => _api.RefreshAsync(refreshToken));
            })!;
        }

        try
        {
            return await refresh.Value;
        }
        catch
        {
            _cache.Remove(key);
            throw;
        }
    }

    private static async Task EndAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static ClaimsPrincipal CreatePrincipal(AuthResponse s) => new(new ClaimsIdentity(new[]
    {
        new Claim(ClaimTypes.NameIdentifier, s.User.Id.ToString(CultureInfo.InvariantCulture)),
        new Claim(ClaimTypes.Name, s.User.FullName),
        new Claim(ClaimTypes.Email, s.User.Email),
        new Claim(ClaimTypes.Role, s.User.Role),
        new Claim(BearerTokenHandler.AccessTokenClaim, s.AccessToken),
        new Claim(RefreshTokenClaim, s.RefreshToken),
        new Claim(AccessExpiresClaim, Utc(s.ExpiresAt).ToString("O", CultureInfo.InvariantCulture))
    }, CookieAuthenticationDefaults.AuthenticationScheme));

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
