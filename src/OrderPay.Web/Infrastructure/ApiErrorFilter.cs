using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using OrderPay.Web.Models;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Infrastructure;

/// <summary>
/// Controller'ların kendisi yakalamadığı API hatalarını tek yerde ele alır:
/// - 401: JWT'nin süresi dolmuş → çıkış yap, giriş sayfasına yönlendir.
/// - API'ye ulaşılamıyor / zaman aşımı → kullanıcıya anlaşılır hata sayfası.
/// - Diğer API hataları → API'nin döndüğü mesajla hata sayfası.
/// </summary>
public class ApiErrorFilter : IAsyncExceptionFilter
{
    private readonly ILogger<ApiErrorFilter> _logger;
    private readonly IModelMetadataProvider _metadata;

    public ApiErrorFilter(ILogger<ApiErrorFilter> logger, IModelMetadataProvider metadata)
    {
        _logger = logger;
        _metadata = metadata;
    }

    public async Task OnExceptionAsync(ExceptionContext context)
    {
        switch (context.Exception)
        {
            case ApiException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden }:
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                var returnUrl = context.HttpContext.Request.Path + context.HttpContext.Request.QueryString;
                context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl, expired = true });
                break;

            case ApiException api:
                _logger.LogWarning("API hatası {Status}: {Message}", (int)api.StatusCode, api.Message);
                context.Result = ErrorView(api.Message, StatusCodes.Status502BadGateway);
                break;

            case HttpRequestException or TaskCanceledException when !context.HttpContext.RequestAborted.IsCancellationRequested:
                _logger.LogError(context.Exception, "OrderPay API'sine ulaşılamadı.");
                context.Result = ErrorView("Şu an mağaza servisine ulaşılamıyor. Lütfen biraz sonra tekrar deneyin.",
                    StatusCodes.Status503ServiceUnavailable);
                break;

            default:
                return; // Bilinmeyen hatalar normal hata akışına (UseExceptionHandler) bırakılır.
        }

        context.ExceptionHandled = true;
    }

    private ViewResult ErrorView(string message, int statusCode) => new()
    {
        ViewName = "ApiError",
        StatusCode = statusCode,
        ViewData = new ViewDataDictionary(_metadata, new ModelStateDictionary()) { Model = new ApiErrorViewModel(message) }
    };
}
