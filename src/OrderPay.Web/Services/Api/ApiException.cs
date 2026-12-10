using System.Net;
using System.Text.Json;

namespace OrderPay.Web.Services.Api;

/// <summary>
/// API'den başarısız (2xx olmayan) bir cevap geldiğinde fırlatılır.
/// API hataları ProblemDetails (RFC 7807) formatında döndüğü için mesajı oradan okuyoruz.
/// </summary>
public class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public ApiException(HttpStatusCode statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    public static async Task<ApiException> FromResponseAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var message = await ReadProblemMessageAsync(response, ct)
                      ?? $"API isteği başarısız oldu ({(int)response.StatusCode}).";
        return new ApiException(response.StatusCode, message);
    }

    private static async Task<string?> ReadProblemMessageAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(body))
                return null;

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            // Model doğrulama hataları: { "errors": { "Name": ["..."], ... } }
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(e => e.Value.EnumerateArray().Select(v => v.GetString()))
                    .Where(m => !string.IsNullOrWhiteSpace(m));
                var joined = string.Join(" ", messages);
                if (joined.Length > 0)
                    return joined;
            }

            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                return detail.GetString();

            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                return title.GetString();
        }
        catch (JsonException)
        {
            // Gövde JSON değilse varsayılan mesaj kullanılır.
        }

        return null;
    }
}
