using System.ComponentModel.DataAnnotations;
using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Models;

public class LoginForm
{
    [Required(ErrorMessage = "Kullanıcı adı zorunlu.")]
    [Display(Name = "Kullanıcı adı")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunlu.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;
}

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
    public List<OrderDto> Orders { get; init; } = new();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public bool HasNextPage => Orders.Count == PageSize;
}
