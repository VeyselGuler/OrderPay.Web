using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OrderPay.Web.Services.Api;

/// <summary>
/// Typed HttpClient. HttpClient örneği IHttpClientFactory tarafından yönetilir;
/// böylece "new HttpClient()" ile oluşan socket tükenmesi ve DNS önbellek sorunları yaşanmaz.
/// JWT başlığı burada değil, BearerTokenHandler'da ekleniyor.
/// </summary>
public class OrderPayApiClient : IOrderPayApiClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _http;

    public OrderPayApiClient(HttpClient http) => _http = http;

    public Task<List<ProductDto>> GetProductsAsync(CancellationToken ct = default) =>
        GetAsync<List<ProductDto>>("api/products", ct);

    public Task<List<ProductDto>> SearchProductsAsync(
        string? search, string? category, ProductSort sort, CancellationToken ct = default)
    {
        // Kullanıcının yazdığı metin URL'ye elle eklenmez; QueryString.Create özel karakterleri kodlar.
        var query = QueryString.Create(new Dictionary<string, string?>
        {
            ["search"] = search,
            ["category"] = category,
            ["sort"] = sort.ToString()
        });
        return GetAsync<List<ProductDto>>("api/products" + query, ct);
    }

    public Task<ProductDto?> GetProductAsync(int id, CancellationToken ct = default) =>
        GetOrNullAsync<ProductDto>($"api/products/{id}", ct);

    public Task<List<string>> GetCategoriesAsync(CancellationToken ct = default) =>
        GetAsync<List<string>>("api/products/categories", ct);

    public Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default) =>
        PostAsync<ProductDto>("api/products", request, ct);

    public Task<List<AdminProductDto>> GetAdminProductsAsync(CancellationToken ct = default) =>
        GetAsync<List<AdminProductDto>>("api/admin/products", ct);

    public Task<AdminProductDto?> GetAdminProductAsync(int id, CancellationToken ct = default) =>
        GetOrNullAsync<AdminProductDto>($"api/admin/products/{id}", ct);

    public async Task<AdminProductDto> UpdateProductAsync(int id, UpdateProductRequest request, CancellationToken ct = default)
    {
        using var response = await _http.PutAsJsonAsync($"api/admin/products/{id}", request, Json, ct);
        return await ReadAsync<AdminProductDto>(response, ct);
    }

    public async Task UploadProductImageAsync(int id, Stream content, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StreamContent(content), "file", "image"); // Dosya adını ve türünü API kendisi belirler.

        using var response = await _http.PostAsync($"api/admin/products/{id}/image", form, ct);
        if (!response.IsSuccessStatusCode)
            throw await ApiException.FromResponseAsync(response, ct);
    }

    public Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default) =>
        PostAsync<OrderDto>("api/orders", request, ct);

    public async Task<OrderDto?> GetOrderAsync(int id, string? orderKey, CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, $"api/orders/{id}");
        AddOrderKey(message, orderKey);
        using var response = await _http.SendAsync(message, ct);
        return response.StatusCode == HttpStatusCode.NotFound ? null : await ReadAsync<OrderDto>(response, ct);
    }

    public Task<List<OrderDto>> GetMyOrdersAsync(int page, int pageSize, CancellationToken ct = default) =>
        GetAsync<List<OrderDto>>($"api/orders/mine?page={page}&pageSize={pageSize}", ct);

    private static void AddOrderKey(HttpRequestMessage message, string? orderKey)
    {
        if (!string.IsNullOrEmpty(orderKey))
            message.Headers.Add("X-Order-Key", orderKey);
    }

    public Task<List<OrderDto>> GetOrdersAsync(
        int page, int pageSize, OrderStatus? status = null, bool refundPending = false, CancellationToken ct = default) =>
        GetAsync<List<OrderDto>>(
            $"api/orders?page={page}&pageSize={pageSize}&status={status}&refundPending={refundPending}", ct);

    public Task<CouponQuoteDto> GetCouponQuoteAsync(string code, decimal subtotal, CancellationToken ct = default) =>
        GetAsync<CouponQuoteDto>(
            $"api/coupons/{Uri.EscapeDataString(code)}?subtotal={subtotal.ToString(CultureInfo.InvariantCulture)}", ct);

    public Task<List<AdminCouponDto>> GetCouponsAsync(CancellationToken ct = default) =>
        GetAsync<List<AdminCouponDto>>("api/admin/coupons", ct);

    public Task CreateCouponAsync(CreateCouponRequest request, CancellationToken ct = default) =>
        PostAsync<AdminCouponDto>("api/admin/coupons", request, ct);

    public async Task SetCouponActiveAsync(int id, bool isActive, CancellationToken ct = default)
    {
        using var response = await _http.PutAsJsonAsync(
            $"api/admin/coupons/{id}/active", new SetCouponActiveRequest(isActive), Json, ct);
        await ReadAsync<AdminCouponDto>(response, ct);
    }

    public Task<List<PartnerCommissionDto>> GetCommissionsAsync(CancellationToken ct = default) =>
        GetAsync<List<PartnerCommissionDto>>("api/admin/commissions", ct);

    public Task<OrderDto> CancelOrderAsync(int id, string? reason, string? orderKey, CancellationToken ct = default) =>
        PostOrderStepAsync($"api/orders/{id}/cancel", new ReasonRequest(reason), orderKey, ct);

    public Task<OrderDto> RequestReturnAsync(int id, string? reason, string? orderKey, CancellationToken ct = default) =>
        PostOrderStepAsync($"api/orders/{id}/return", new ReasonRequest(reason), orderKey, ct);

    public Task<OrderDto> PrepareOrderAsync(int id, CancellationToken ct = default) =>
        PostOrderStepAsync($"api/admin/orders/{id}/prepare", null, null, ct);

    public Task<OrderDto> ShipOrderAsync(int id, ShipOrderRequest request, CancellationToken ct = default) =>
        PostOrderStepAsync($"api/admin/orders/{id}/ship", request, null, ct);

    public Task<OrderDto> DeliverOrderAsync(int id, CancellationToken ct = default) =>
        PostOrderStepAsync($"api/admin/orders/{id}/deliver", null, null, ct);

    public Task<OrderDto> DecideReturnAsync(int id, ReturnDecisionRequest request, CancellationToken ct = default) =>
        PostOrderStepAsync($"api/admin/orders/{id}/return-decision", request, null, ct);

    public Task<OrderDto> RetryRefundAsync(int id, CancellationToken ct = default) =>
        PostOrderStepAsync($"api/admin/orders/{id}/retry-refund", null, null, ct);

    private async Task<OrderDto> PostOrderStepAsync(string url, object? body, string? orderKey, CancellationToken ct)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, url);
        if (body is not null)
            message.Content = JsonContent.Create(body, body.GetType(), options: Json);
        AddOrderKey(message, orderKey);
        using var response = await _http.SendAsync(message, ct);
        return await ReadAsync<OrderDto>(response, ct);
    }

    public async Task<PaymentResultDto> PayOrderAsync(
        int orderId, PayOrderRequest request, string idempotencyKey, string? orderKey, CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, $"api/orders/{orderId}/payments")
        {
            Content = JsonContent.Create(request, options: Json)
        };
        // Aynı anahtarla gelen ikinci istek API'de tekrar para çekmez, ilk sonucu döner.
        message.Headers.Add("Idempotency-Key", idempotencyKey);
        AddOrderKey(message, orderKey);

        using var response = await _http.SendAsync(message, ct);

        // 402 bir "hata" değil, iş sonucu: kart reddedildi. Gövdede PaymentResultDto var.
        if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.PaymentRequired)
            return (await response.Content.ReadFromJsonAsync<PaymentResultDto>(Json, ct))!;

        throw await ApiException.FromResponseAsync(response, ct);
    }

    public Task<PaymentOptionsDto> GetPaymentOptionsAsync(CancellationToken ct = default) =>
        GetAsync<PaymentOptionsDto>("api/payments/options", ct);

    public async Task<PaymentPageDto> OpenPaymentPageAsync(int orderId, string? orderKey, CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, $"api/orders/{orderId}/payment-page");
        AddOrderKey(message, orderKey);
        using var response = await _http.SendAsync(message, ct);
        return await ReadAsync<PaymentPageDto>(response, ct);
    }

    public Task<HostedPaymentDto> FinishPaymentAsync(string token, CancellationToken ct = default) =>
        PostAsync<HostedPaymentDto>("api/payments/finish", new FinishPaymentRequest(token), ct);

    public Task<DashboardDto> GetDashboardAsync(int days, CancellationToken ct = default) =>
        GetAsync<DashboardDto>($"api/admin/dashboard?days={days}", ct);

    public Task RequestPasswordResetAsync(string email, CancellationToken ct = default) =>
        PostNoContentAsync("api/auth/forgot-password", new ForgotPasswordRequest(email), ct);

    public Task ResetPasswordAsync(string token, string newPassword, CancellationToken ct = default) =>
        PostNoContentAsync("api/auth/reset-password", new ResetPasswordRequest(token, newPassword), ct);

    private async Task PostNoContentAsync(string url, object body, CancellationToken ct)
    {
        using var response = await _http.PostAsJsonAsync(url, body, Json, ct);
        if (!response.IsSuccessStatusCode)
            throw await ApiException.FromResponseAsync(response, ct);
    }

    public Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default) =>
        PostAsync<AuthResponse>("api/auth/register", request, ct);

    public Task<AuthResponse?> LoginAsync(string email, string password, CancellationToken ct = default) =>
        PostAuthAsync("api/auth/login", new LoginRequest(email, password), ct);

    public Task<AuthResponse?> RefreshAsync(string refreshToken, CancellationToken ct = default) =>
        PostAuthAsync("api/auth/refresh", new RefreshRequest(refreshToken), ct);

    public async Task LogoutAsync(string refreshToken, CancellationToken ct = default)
    {
        using var response = await _http.PostAsJsonAsync("api/auth/logout", new RefreshRequest(refreshToken), Json, ct);
        if (!response.IsSuccessStatusCode)
            throw await ApiException.FromResponseAsync(response, ct);
    }

    private async Task<AuthResponse?> PostAuthAsync(string url, object body, CancellationToken ct)
    {
        using var response = await _http.PostAsJsonAsync(url, body, Json, ct);
        return response.StatusCode == HttpStatusCode.Unauthorized ? null : await ReadAsync<AuthResponse>(response, ct);
    }

    private async Task<T> GetAsync<T>(string url, CancellationToken ct)
    {
        using var response = await _http.GetAsync(url, ct);
        return await ReadAsync<T>(response, ct);
    }

    private async Task<T?> GetOrNullAsync<T>(string url, CancellationToken ct) where T : class
    {
        using var response = await _http.GetAsync(url, ct);
        return response.StatusCode == HttpStatusCode.NotFound ? null : await ReadAsync<T>(response, ct);
    }

    private async Task<T> PostAsync<T>(string url, object body, CancellationToken ct)
    {
        using var response = await _http.PostAsJsonAsync(url, body, Json, ct);
        return await ReadAsync<T>(response, ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
            throw await ApiException.FromResponseAsync(response, ct);

        return (await response.Content.ReadFromJsonAsync<T>(Json, ct))!;
    }
}
