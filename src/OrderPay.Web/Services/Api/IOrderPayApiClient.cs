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
    Task<List<OrderDto>> GetOrdersAsync(
        int page, int pageSize, OrderStatus? status = null, bool refundPending = false, CancellationToken ct = default);

    /// <summary>Kupon bu tutarda geçerli değilse nedenini taşıyan 400 (ApiException).</summary>
    Task<CouponQuoteDto> GetCouponQuoteAsync(string code, decimal subtotal, CancellationToken ct = default);
    Task<List<AdminCouponDto>> GetCouponsAsync(CancellationToken ct = default);
    Task CreateCouponAsync(CreateCouponRequest request, CancellationToken ct = default);
    Task SetCouponActiveAsync(int id, bool isActive, CancellationToken ct = default);
    Task<List<PartnerCommissionDto>> GetCommissionsAsync(CancellationToken ct = default);

    // Sipariş adımları: sırası gelmemişse 400, sipariş bu sırada değiştiyse 409 (ApiException).
    Task<OrderDto> CancelOrderAsync(int id, string? reason, string? orderKey, CancellationToken ct = default);
    Task<OrderDto> RequestReturnAsync(int id, string? reason, string? orderKey, CancellationToken ct = default);
    Task<OrderDto> PrepareOrderAsync(int id, CancellationToken ct = default);
    Task<OrderDto> ShipOrderAsync(int id, ShipOrderRequest request, CancellationToken ct = default);
    Task<OrderDto> DeliverOrderAsync(int id, CancellationToken ct = default);
    Task<OrderDto> DecideReturnAsync(int id, ReturnDecisionRequest request, CancellationToken ct = default);
    Task<OrderDto> RetryRefundAsync(int id, CancellationToken ct = default);

    /// <summary>Giriş yapmış üyenin kendi siparişleri.</summary>
    Task<List<OrderDto>> GetMyOrdersAsync(int page, int pageSize, CancellationToken ct = default);

    /// <summary>Ödeme 200 (başarılı) veya 402 (reddedildi) dönerse sonuç döner; diğer hatalarda ApiException fırlatır.</summary>
    Task<PaymentResultDto> PayOrderAsync(int orderId, PayOrderRequest request, string idempotencyKey, string? orderKey, CancellationToken ct = default);

    /// <summary>true ise kart formu gösterilmez, müşteri iyzico'nun sayfasına yönlendirilir.</summary>
    Task<PaymentOptionsDto> GetPaymentOptionsAsync(CancellationToken ct = default);
    Task<PaymentPageDto> OpenPaymentPageAsync(int orderId, string? orderKey, CancellationToken ct = default);

    /// <summary>Ödeme sayfasından dönen token'ın sonucu. API sonucu iyzico'ya sorar.</summary>
    Task<HostedPaymentDto> FinishPaymentAsync(string token, CancellationToken ct = default);

    Task<DashboardDto> GetDashboardAsync(int days, CancellationToken ct = default);

    /// <summary>E-posta kayıtlı olmasa da hata vermez.</summary>
    Task RequestPasswordResetAsync(string email, CancellationToken ct = default);

    /// <summary>Bağlantı geçersizse 400 (ApiException).</summary>
    Task ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default);

    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

    /// <summary>E-posta/şifre yanlışsa null döner.</summary>
    Task<AuthResponse?> LoginAsync(string email, string password, CancellationToken ct = default);

    /// <summary>Refresh token artık geçerli değilse null döner.</summary>
    Task<AuthResponse?> RefreshAsync(string refreshToken, CancellationToken ct = default);
    Task LogoutAsync(string refreshToken, CancellationToken ct = default);
}
