using System.ComponentModel.DataAnnotations;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Models;

public class ProductForm
{
    [Required(ErrorMessage = "Ürün adı zorunlu.")]
    [StringLength(200, ErrorMessage = "Ürün adı en fazla 200 karakter olabilir.")]
    [Display(Name = "Ürün adı")]
    public string Name { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "Kategori en fazla 60 karakter olabilir.")]
    [Display(Name = "Kategori")]
    public string? Category { get; set; }

    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Range(0.01, 1_000_000, ErrorMessage = "Fiyat 0'dan büyük olmalı.")]
    [Display(Name = "Fiyat (₺)")]
    public decimal Price { get; set; }

    [Range(0, 100_000, ErrorMessage = "Stok 0 veya daha büyük olmalı.")]
    [Display(Name = "Stok")]
    public int Stock { get; set; }

    [Display(Name = "Satışta")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Görsel")]
    public IFormFile? Image { get; set; }

    [Display(Name = "Mevcut görseli kaldır")]
    public bool RemoveImage { get; set; }

    // Düzenlemede sayfa açıldığındaki değerler; formda gizli alan olarak taşınır.
    public string? ImageUrl { get; set; }
    public string? Version { get; set; }
}

public enum ProductFilter
{
    All,
    OnSale,
    OffSale,
    LowStock
}

public class AdminProductsViewModel
{
    public const int LowStockLimit = 5;

    public required List<AdminProductDto> All { get; init; }
    public ProductFilter Filter { get; init; }

    public List<AdminProductDto> Products => All.Where(p => Matches(p, Filter)).ToList();
    public int CountOf(ProductFilter filter) => All.Count(p => Matches(p, filter));

    private static bool Matches(AdminProductDto p, ProductFilter filter) => filter switch
    {
        ProductFilter.OnSale => p.IsActive,
        ProductFilter.OffSale => !p.IsActive,
        ProductFilter.LowStock => p.IsActive && p.Stock <= LowStockLimit,
        _ => true
    };
}

public class ProductEditViewModel
{
    /// <summary>Yeni ürün eklerken null.</summary>
    public int? Id { get; init; }
    public ProductForm Form { get; init; } = new();
    public List<string> Categories { get; init; } = new();
}

public class AdminOrdersViewModel
{
    public OrderStatus? Status { get; init; }
    public bool RefundPending { get; init; }
    public List<OrderDto> Orders { get; init; } = new();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public bool HasNextPage => Orders.Count == PageSize;
}

public class CouponForm
{
    [Required(ErrorMessage = "Kupon kodu zorunlu.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "Kod 3-30 karakter olmalı.")]
    [Display(Name = "Kupon kodu")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "İndirim türü")]
    public DiscountType DiscountType { get; set; }

    [Range(0.01, 1_000_000, ErrorMessage = "İndirim 0'dan büyük olmalı.")]
    [Display(Name = "İndirim (% veya ₺)")]
    public decimal Value { get; set; } = 10;

    [Range(0, 1_000_000, ErrorMessage = "0 ile 1.000.000 arasında olmalı.")]
    [Display(Name = "En düşük sepet tutarı (₺)")]
    public decimal MinOrderTotal { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "En az 1 olmalı.")]
    [Display(Name = "Kullanım hakkı")]
    public int? MaxUses { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Son gün")]
    public DateTime? LastDay { get; set; }

    [StringLength(100, ErrorMessage = "En fazla 100 karakter olabilir.")]
    [Display(Name = "Satış ortağı")]
    public string? PartnerName { get; set; }

    [Range(0, 50, ErrorMessage = "0 ile 50 arasında olmalı.")]
    [Display(Name = "Komisyon (%)")]
    public decimal? CommissionRate { get; set; }
}

public class AdminCouponsViewModel
{
    public List<AdminCouponDto> Coupons { get; init; } = new();
    public List<PartnerCommissionDto> Commissions { get; init; } = new();
}
