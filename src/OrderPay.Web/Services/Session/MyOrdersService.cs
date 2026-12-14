using System.Text.Json;

namespace OrderPay.Web.Services.Session;

/// <summary>
/// Bu oturumda oluşturulan siparişlerin erişim anahtarları. Misafir, üye olmadan siparişini bu anahtarla öder.
/// Siparişin kime ait olduğuna burada değil API'de karar verilir; URL'deki id'yi değiştirmek işe yaramaz.
/// </summary>
public class MyOrdersService
{
    private const string SessionKey = "order-keys";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public MyOrdersService(IHttpContextAccessor httpContextAccessor) => _httpContextAccessor = httpContextAccessor;

    private ISession Session => _httpContextAccessor.HttpContext!.Session;

    public void Remember(int orderId, string? accessKey)
    {
        if (string.IsNullOrEmpty(accessKey))
            return;
        var keys = GetKeys();
        keys[orderId] = accessKey;
        Session.SetString(SessionKey, JsonSerializer.Serialize(keys));
    }

    /// <summary>Anahtar yoksa null; üye ise kendi siparişine giriş bilgisiyle erişir.</summary>
    public string? KeyOf(int orderId) => GetKeys().GetValueOrDefault(orderId);

    private Dictionary<int, string> GetKeys()
    {
        var json = Session.GetString(SessionKey);
        return json is null ? new() : JsonSerializer.Deserialize<Dictionary<int, string>>(json) ?? new();
    }
}
