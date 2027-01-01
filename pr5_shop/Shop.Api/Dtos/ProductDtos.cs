using System.ComponentModel.DataAnnotations;

namespace Shop.Api.Dtos;

public record ProductDto(
    int Id, int CategoryId, string Sku, string Name,
    string? Description, decimal Price, int Stock, bool IsActive);

public record SaveProductDto(
    [Range(1, int.MaxValue)] int CategoryId,
    [Required, StringLength(20)] string Sku,
    [Required, StringLength(100)] string Name,
    [StringLength(1000)] string? Description,
    [Range(0.01, 1_000_000_000)] decimal Price,
    [Range(0, int.MaxValue)] int Stock,
    bool IsActive);
