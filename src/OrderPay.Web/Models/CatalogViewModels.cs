using OrderPay.Web.Services.Api;

namespace OrderPay.Web.Models;

public class CatalogViewModel
{
    public List<ProductDto> Products { get; init; } = new();
    public List<string> Categories { get; init; } = new();
    public string? Search { get; init; }
    public string? Category { get; init; }
    public ProductSort Sort { get; init; }
    public bool IsFiltered => !string.IsNullOrWhiteSpace(Search) || !string.IsNullOrWhiteSpace(Category);
}

public class ProductDetailViewModel
{
    public required ProductDto Product { get; init; }
    public List<ProductDto> Related { get; init; } = new();
}
