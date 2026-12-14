using System.Net.Http.Headers;

namespace OrderPay.Web.Services.Api;

/// <summary>
/// Giden her API isteğine, giriş yapmış kullanıcının JWT'sini "Authorization: Bearer ..." olarak ekler.
/// Token, tarayıcıya açık verilmez; şifreli ve HttpOnly auth cookie'sinin içindeki claim'de durur.
/// </summary>
public class BearerTokenHandler : DelegatingHandler
{
    public const string AccessTokenClaim = "access_token";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public BearerTokenHandler(IHttpContextAccessor httpContextAccessor) =>
        _httpContextAccessor = httpContextAccessor;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = _httpContextAccessor.HttpContext?.User.FindFirst(AccessTokenClaim)?.Value;
        if (!string.IsNullOrEmpty(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return base.SendAsync(request, cancellationToken);
    }
}
