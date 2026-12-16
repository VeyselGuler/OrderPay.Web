namespace OrderPay.Web.Services.Api;

// OrderPay API'sinin sözleşmesi (contract). API projesine referans vermek yerine
// burada kopyası tutuluyor: iki uygulama birbirinden bağımsız derlenip deploy edilebilsin diye.

public enum OrderStatus
{
    Pending,
    Paid,
    PaymentFailed,
    Cancelled,
    Preparing,
    Shipped,
    Delivered,
    ReturnRequested,
    Returned
}

public record ProductDto(
    int Id, string Name, decimal Price, int Stock, string Description, string Category, string? ImageUrl);

public enum ProductSort
{
    Name,
    PriceAsc,
    PriceDesc
}

public record CreateProductRequest(
    string Name, decimal Price, int Stock, string? Description, string? Category, string? ImageUrl);

/// <summary>Version: ürünün okunduğu andaki sürümü. Kaydederken geri gönderilir, ürün değiştiyse API 409 döner.</summary>
public record AdminProductDto(
    int Id, string Name, decimal Price, int Stock, string Description, string Category, string? ImageUrl,
    bool IsActive, string Version)
{
    public ProductDto ToProduct() => new(Id, Name, Price, Stock, Description, Category, ImageUrl);
}

public record UpdateProductRequest(
    string Name, decimal Price, int Stock, string? Description, string? Category, string? ImageUrl,
    bool IsActive, string Version);

public record OrderItemRequest(int ProductId, int Quantity);

public record ShippingAddressDto(string FullName, string Phone, string City, string District, string AddressLine);

public record CreateOrderRequest(string CustomerEmail, List<OrderItemRequest> Items, ShippingAddressDto ShippingAddress, string? CouponCode);

public record OrderItemDto(int ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderDto(
    int Id,
    string OrderNumber,
    string CustomerEmail,
    OrderStatus Status,
    string? CouponCode,
    decimal DiscountAmount,
    decimal TotalAmount, // Ödenecek tutar, indirim düşülmüş
    DateTime CreatedAt,
    DateTime? PaidAt,
    List<OrderItemDto> Items,
    ShippingAddressDto? ShippingAddress,
    string? Carrier,
    string? TrackingNumber,
    DateTime? DeliveredAt,
    bool IsRefundPending,
    bool CanCancel, // Kurallar API'de; arayüz sadece butonu gösterip göstermeyeceğini öğrenir
    bool CanReturn,
    List<OrderEventDto> History, // Listelerde boş gelir
    string? AccessKey = null) // Sadece sipariş oluşturulurken dolu gelir
{
    public bool CanPay => Status is OrderStatus.Pending or OrderStatus.PaymentFailed;
}

public record OrderEventDto(OrderStatus Status, string? Note, DateTime CreatedAt);

public record ReasonRequest(string? Reason);

public record ShipOrderRequest(string Carrier, string TrackingNumber);

public record ReturnDecisionRequest(bool Approve, bool Restock, string? Note);

public record PayOrderRequest(
    string CardHolderName,
    string CardNumber,
    string ExpireMonth,
    string ExpireYear,
    string Cvc);

public record PaymentResultDto(
    bool IsSuccess,
    string OrderNumber,
    OrderStatus OrderStatus,
    decimal Amount,
    string? ProviderPaymentId,
    string? ErrorMessage,
    bool IsReplay);

public record PaymentOptionsDto(bool HostedPage);

public record PaymentPageDto(string Url);

public record FinishPaymentRequest(string Token);

public enum HostedPaymentOutcome { Pending, Failed, Paid, Refunded }

public record HostedPaymentDto(int OrderId, HostedPaymentOutcome Outcome, string? Message);

public record DashboardDto(
    int Days, decimal Revenue, int PaidOrders, decimal AverageBasket, decimal RefundedAmount, int RefundedOrders,
    int ToPrepare, int ReturnRequests, int RefundPending, int UnsentEmails,
    List<DailySalesDto> Daily, List<TopProductDto> TopProducts, List<LowStockDto> LowStock);

public record DailySalesDto(DateOnly Date, decimal Revenue, int Orders);

public record TopProductDto(int ProductId, string Name, int Quantity, decimal Sales);

public record LowStockDto(int ProductId, string Name, int Stock);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Token, string NewPassword);

public record RegisterRequest(string FullName, string Email, string Password);

public record LoginRequest(string Email, string Password);

public record RefreshRequest(string RefreshToken);

public record UserDto(int Id, string FullName, string Email, string Role);

public record AuthResponse(
    string AccessToken, DateTime ExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt, UserDto User);

public enum DiscountType
{
    Percent,
    Amount
}

public record CouponQuoteDto(string Code, decimal Discount);

public record CreateCouponRequest(
    string Code, DiscountType DiscountType, decimal Value, decimal MinOrderTotal, int? MaxUses,
    DateTime? ExpiresAt, string? PartnerName, decimal CommissionRate);

public record SetCouponActiveRequest(bool IsActive);

public record AdminCouponDto(
    int Id, string Code, DiscountType DiscountType, decimal Value, decimal MinOrderTotal, int? MaxUses, int UsedCount,
    DateTime? ExpiresAt, bool IsActive, string? PartnerName, decimal CommissionRate);

public record PartnerCommissionDto(string PartnerName, int OrderCount, decimal Sales, decimal Pending, decimal Earned);
