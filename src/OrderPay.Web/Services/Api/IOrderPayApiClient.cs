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

    /// <summary>Sipariş yoksa ya da bu kullanıcıya ait değilse null döner. orderKey: misafir siparişinin erişim anahtarı.</summary>
    Task<OrderDto?> GetOrderAsync(int id, string? orderKey, CancellationToken ct = default);
    Task<List<OrderDto>> GetOrdersAsync(int page, int pageSize, CancellationToken ct = default);

    /// <summary>Giriş yapmış üyenin kendi siparişleri.</summary>
    Task<List<OrderDto>> GetMyOrdersAsync(int page, int pageSize, CancellationToken ct = default);

    /// <summary>Ödeme 200 (başarılı) veya 402 (reddedildi) dönerse sonuç döner; diğer hatalarda ApiException fırlatır.</summary>
    Task<PaymentResultDto> PayOrderAsync(int orderId, PayOrderRequest request, string idempotencyKey, string? orderKey, CancellationToken ct = default);

    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>E-posta/şifre yanlışsa null döner.</summary>
    Task<AuthResponse?> LoginAsync(string email, string password, CancellationToken ct = default);

    /// <summary>Refresh token artık geçerli değilse null döner.</summary>
    Task<AuthResponse?> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);
}
