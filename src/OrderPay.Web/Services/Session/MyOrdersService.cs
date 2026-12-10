using System.Text.Json;

namespace OrderPay.Web.Services.Session;

/// <summary>
/// Bu oturumda oluşturulan siparişlerin id'leri. Ödeme sayfası sadece bu siparişler için açılır;
/// böylece biri URL'deki id'yi değiştirip başkasının siparişini göremez/ödeyemez.
/// </summary>
public class MyOrdersService
{
    private const string SessionKey = "my-orders";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public MyOrdersService(IHttpContextAccessor httpContextAccessor) => _httpContextAccessor = httpContextAccessor;

    private ISession Session => _httpContextAccessor.HttpContext!.Session;

    public void Remember(int orderId)
    {
        var ids = GetIds();
        if (ids.Add(orderId))
            Session.SetString(SessionKey, JsonSerializer.Serialize(ids));
    }

    public bool Owns(int orderId) => GetIds().Contains(orderId);

    private HashSet<int> GetIds()
    {
        var json = Session.GetString(SessionKey);
        return json is null ? new HashSet<int>() : JsonSerializer.Deserialize<HashSet<int>>(json) ?? new HashSet<int>();
    }
}
