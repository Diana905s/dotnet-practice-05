using System.ComponentModel.DataAnnotations;

namespace Shop.BLL.Products;

// Параметри списку товарів (з рядка запиту)
public class ProductQuery
{
    [Range(1, 1_000_000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 10;
    public int? CategoryId { get; set; }
    [StringLength(100)] public string? Search { get; set; }

    [RegularExpression("^(name|price)$", ErrorMessage = "sortBy: name або price.")]
    public string SortBy { get; set; } = "name";
    public bool Desc { get; set; }
}

public record ProductListItemDto(
    int Id, string Category, string Sku, string Name, decimal Price, int Stock);

public record ProductDetailsDto(
    int Id, int CategoryId, string Category, string Sku, string Name,
    string? Description, decimal Price, int Stock, bool IsActive);

// Для вкладеного маршруту /api/categories/{id}/products
public record ProductDto(
    int Id, int CategoryId, string Sku, string Name,
    string? Description, decimal Price, int Stock, bool IsActive);

public record SaveProductDto(
    [Range(1, int.MaxValue)] int CategoryId,
    [Required, RegularExpression("^[A-Z0-9-]{3,20}$",
        ErrorMessage = "Sku: 3-20 символів A-Z, 0-9 або дефіс.")] string Sku,
    [Required, StringLength(100, MinimumLength = 2)] string Name,
    [StringLength(1000)] string? Description,
    [Range(0.01, 1_000_000_000)] decimal Price,
    [Range(0, int.MaxValue)] int Stock,
    bool IsActive);
