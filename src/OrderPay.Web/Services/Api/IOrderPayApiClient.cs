namespace OrderPay.Web.Services.Api;

/// <summary>OrderPay API'sini çağıran istemci. Controller'lar HTTP detayını bilmez, sadece bu arayüzü kullanır.</summary>
public interface IOrderPayApiClient
{
    Task<List<ProductDto>> GetProductsAsync(CancellationToken ct = default);
    Task<List<ProductDto>> SearchProductsAsync(string? search, string? category, ProductSort sort, CancellationToken ct = default);

    /// <summary>Ürün yoksa null döner.</summary>
    Task<ProductDto?> GetProductAsync(int id, CancellationToken ct = default);
    Task<List<string>> GetCategoriesAsync(CancellationToken ct = default);
    Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default);

    Task<List<AdminProductDto>> GetAdminProductsAsync(CancellationToken ct = default);

    /// <summary>Ürün yoksa null döner.</summary>
    Task<AdminProductDto?> GetAdminProductAsync(int id, CancellationToken ct = default);
    Task<AdminProductDto> UpdateProductAsync(int id, UpdateProductRequest request, CancellationToken ct = default);
    Task UploadProductImageAsync(int id, Stream content, CancellationToken ct = default);

    Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default);
    Task<OrderDto?> GetOrderAsync(int id, CancellationToken ct = default);
    Task<List<OrderDto>> GetOrdersAsync(int page, int pageSize, CancellationToken ct = default);

    /// <summary>Ödeme 200 (başarılı) veya 402 (reddedildi) dönerse sonuç döner; diğer hatalarda ApiException fırlatır.</summary>
    Task<PaymentResultDto> PayOrderAsync(int orderId, PayOrderRequest request, string idempotencyKey, CancellationToken ct = default);

    /// <summary>Kullanıcı adı/şifre yanlışsa null döner.</summary>
    Task<LoginResponse?> LoginAsync(string username, string password, CancellationToken ct = default);
}
