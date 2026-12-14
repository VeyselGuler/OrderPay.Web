using System.Text.Json;

namespace OrderPay.Web.Services.Session;

/// <summary>
/// Sepet, oturumda (session) sadece "ürünId → adet" olarak tutulur.
/// Fiyat burada saklanmaz: gösterirken API'den güncel fiyat çekilir, asıl tutarı da sipariş anında API hesaplar.
/// </summary>
public class CartService
{
    private const string SessionKey = "cart";
    private const string CouponKey = "coupon";
    public const int MaxQuantity = 99;

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CartService(IHttpContextAccessor httpContextAccessor) => _httpContextAccessor = httpContextAccessor;

    private ISession Session => _httpContextAccessor.HttpContext!.Session;

    public IReadOnlyDictionary<int, int> GetItems()
    {
        var json = Session.GetString(SessionKey);
        return json is null
            ? new Dictionary<int, int>()
            : JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? new Dictionary<int, int>();
    }

    public int Count => GetItems().Values.Sum();

    public void Add(int productId, int quantity)
    {
        var items = new Dictionary<int, int>(GetItems());
        items.TryGetValue(productId, out var current);
        items[productId] = Math.Clamp(current + Math.Min(quantity, MaxQuantity), 1, MaxQuantity);
        Save(items);
    }

    public void SetQuantity(int productId, int quantity)
    {
        var items = new Dictionary<int, int>(GetItems());
        if (quantity <= 0)
            items.Remove(productId);
        else
            items[productId] = Math.Min(quantity, MaxQuantity);
        Save(items);
    }

    public void Remove(int productId) => SetQuantity(productId, 0);

    /// <summary>Sadece kod tutulur; indirim her gösterimde API'ye sorulur.</summary>
    public string? CouponCode
    {
        get => Session.GetString(CouponKey);
        set
        {
            if (string.IsNullOrWhiteSpace(value)) Session.Remove(CouponKey);
            else Session.SetString(CouponKey, value.Trim());
        }
    }

    public void Clear()
    {
        Session.Remove(SessionKey);
        Session.Remove(CouponKey);
    }

    private void Save(Dictionary<int, int> items) =>
        Session.SetString(SessionKey, JsonSerializer.Serialize(items));
}
