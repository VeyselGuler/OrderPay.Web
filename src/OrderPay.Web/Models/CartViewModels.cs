namespace OrderPay.Web.Models;

public record CartLine(int ProductId, string Name, decimal UnitPrice, int Quantity, int Stock)
{
    public decimal LineTotal => UnitPrice * Quantity;
    public bool ExceedsStock => Quantity > Stock;
}

public class CartViewModel
{
    public List<CartLine> Lines { get; init; } = new();
    public decimal Subtotal => Lines.Sum(l => l.LineTotal);
    public string? CouponCode { get; init; }
    public decimal Discount { get; init; }
    public decimal Total => Subtotal - Discount;

    /// <summary>Kupon bu sepette geçerli olmadığı için çıkarıldıysa nedeni.</summary>
    public string? CouponWarning { get; init; }
    public bool IsEmpty => Lines.Count == 0;

    /// <summary>Satıştan kalktığı için bu sırada sepetten çıkarılan ürün var mı?</summary>
    public bool HasRemovedItems { get; init; }
    public bool HasStockProblem => Lines.Any(l => l.ExceedsStock);
}
