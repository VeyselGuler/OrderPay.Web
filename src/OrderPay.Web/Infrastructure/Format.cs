using System.Globalization;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Infrastructure;

/// <summary>View'larda para, tarih ve sipariş durumunu Türkçe göstermek için yardımcılar.</summary>
public static class Format
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string Money(decimal value) => value.ToString("C2", Tr);

    // API tarihleri UTC tutuyor; ekranda yerel saate çeviriyoruz.
    public static string Date(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm", Tr);

    public static (string Text, string Css) Status(OrderStatus status) => status switch
    {
        OrderStatus.Paid => ("Ödendi", "bg-success"),
        OrderStatus.Pending => ("Ödeme bekliyor", "bg-warning text-dark"),
        OrderStatus.PaymentFailed => ("Ödeme başarısız", "bg-danger"),
        OrderStatus.Cancelled => ("İptal edildi", "bg-secondary"),
        OrderStatus.Preparing => ("Hazırlanıyor", "bg-info text-dark"),
        OrderStatus.Shipped => ("Kargoda", "bg-primary"),
        OrderStatus.Delivered => ("Teslim edildi", "bg-success"),
        OrderStatus.ReturnRequested => ("İade istendi", "bg-warning text-dark"),
        OrderStatus.Returned => ("İade edildi", "bg-secondary"),
        _ => (status.ToString(), "bg-light text-dark")
    };
}
