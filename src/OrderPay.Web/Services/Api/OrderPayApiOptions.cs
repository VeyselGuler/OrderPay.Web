namespace OrderPay.Web.Services.Api;

public class OrderPayApiOptions
{
    public const string SectionName = "OrderPayApi";

    public string BaseUrl { get; set; } = "http://localhost:5080";
    /// <summary>
    /// Tarayıcının API'ye (ürün görselleri için) ulaştığı adres. Docker'da BaseUrl "http://api:8080" gibi
    /// sadece sunucunun gördüğü bir adres olabilir; o zaman bu ayrıca verilir. Boşsa BaseUrl kullanılır.
    /// </summary>
    public string? PublicBaseUrl { get; set; }

    /// <summary>API'nin döndüğü "/images/..." yolunu tam adrese çevirir; dış adreslere dokunmaz.</summary>
    public string ImageSource(string imageUrl) =>
        imageUrl.StartsWith('/') ? (PublicBaseUrl ?? BaseUrl).TrimEnd('/') + imageUrl : imageUrl;

    public int TimeoutSeconds { get; set; } = 15;
}
