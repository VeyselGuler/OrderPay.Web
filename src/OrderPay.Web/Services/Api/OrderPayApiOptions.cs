namespace OrderPay.Web.Services.Api;

public class OrderPayApiOptions
{
    public const string SectionName = "OrderPayApi";

    public string BaseUrl { get; set; } = "http://localhost:5080";
    public int TimeoutSeconds { get; set; } = 15;
}
