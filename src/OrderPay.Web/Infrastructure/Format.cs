using System.Globalization;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Infrastructure;

/// <summary>View'larda para, tarih ve sipariş durumunu Türkçe göstermek için yardımcılar.</summary>
public static class Format
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static string Money(decimal value) => value.ToString("C2", Tr);

    public static string Number(decimal value) => value.ToString("0.##", Tr);

    public static string Discount(AdminCouponDto c) =>
        c.DiscountType == DiscountType.Percent ? $"%{Number(c.Value)}" : Money(c.Value);

    /// <summary>Kupon ertesi günün başında biter; ekranda geçerli olduğu son gün gösterilir.</summary>
    public static string LastDay(DateTime expiresAt) =>
        DateTime.SpecifyKind(expiresAt, DateTimeKind.Utc).ToLocalTime().AddTicks(-1).ToString("dd.MM.yyyy", Tr);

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
