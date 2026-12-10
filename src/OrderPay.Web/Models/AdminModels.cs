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

    [Range(0.01, 1_000_000, ErrorMessage = "Fiyat 0'dan büyük olmalı.")]
    [Display(Name = "Fiyat (₺)")]
    public decimal Price { get; set; }

    [Range(0, 100_000, ErrorMessage = "Stok 0 veya daha büyük olmalı.")]
    [Display(Name = "Stok")]
    public int Stock { get; set; }
}

public class AdminProductsViewModel
{
    public List<ProductDto> Products { get; init; } = new();
    public ProductForm Form { get; init; } = new();
}

public class AdminOrdersViewModel
{
    public List<OrderDto> Orders { get; init; } = new();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public bool HasNextPage => Orders.Count == PageSize;
}
