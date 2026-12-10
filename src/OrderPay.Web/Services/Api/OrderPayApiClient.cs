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

    public Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken ct = default) =>
        PostAsync<ProductDto>("api/products", request, ct);

    public Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default) =>
        PostAsync<OrderDto>("api/orders", request, ct);

    public async Task<OrderDto?> GetOrderAsync(int id, CancellationToken ct = default)
    {
        using var response = await _http.GetAsync($"api/orders/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        return await ReadAsync<OrderDto>(response, ct);
    }

    public Task<List<OrderDto>> GetOrdersAsync(int page, int pageSize, CancellationToken ct = default) =>
        GetAsync<List<OrderDto>>($"api/orders?page={page}&pageSize={pageSize}", ct);

    public async Task<PaymentResultDto> PayOrderAsync(
        int orderId, PayOrderRequest request, string idempotencyKey, CancellationToken ct = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, $"api/orders/{orderId}/payments")
        {
            Content = JsonContent.Create(request, options: Json)
        };
        // Aynı anahtarla gelen ikinci istek API'de tekrar para çekmez, ilk sonucu döner.
        message.Headers.Add("Idempotency-Key", idempotencyKey);

        using var response = await _http.SendAsync(message, ct);

        // 402 bir "hata" değil, iş sonucu: kart reddedildi. Gövdede PaymentResultDto var.
        if (response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.PaymentRequired)
            return (await response.Content.ReadFromJsonAsync<PaymentResultDto>(Json, ct))!;

        throw await ApiException.FromResponseAsync(response, ct);
    }

    public async Task<LoginResponse?> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        using var response = await _http.PostAsJsonAsync("api/auth/login", new LoginRequest(username, password), Json, ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return null;

        return await ReadAsync<LoginResponse>(response, ct);
    }

    private async Task<T> GetAsync<T>(string url, CancellationToken ct)
    {
        using var response = await _http.GetAsync(url, ct);
        return await ReadAsync<T>(response, ct);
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
