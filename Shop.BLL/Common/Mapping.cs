using Shop.BLL.Categories;
using Shop.BLL.Products;
using Shop.DAL.Entities;

namespace Shop.BLL.Common;

// Ручне перетворення сутностей бази в DTO і навпаки
public static class Mapping
{
    public static CategoryDto ToDto(this Category c) =>
        new(c.Id, c.Name, c.Description);

    public static ProductDto ToDto(this Product p) =>
        new(p.Id, p.CategoryId, p.Sku, p.Name, p.Description, p.Price, p.Stock, p.IsActive);

    public static void Apply(this SaveCategoryDto dto, Category c)
    {
        c.Name = dto.Name;
        c.Description = dto.Description;
    }

    public static void Apply(this SaveProductDto dto, Product p)
    {
        p.CategoryId = dto.CategoryId;
        p.Sku = dto.Sku;
        p.Name = dto.Name;
        p.Description = dto.Description;
        p.Price = dto.Price;
        p.Stock = dto.Stock;
        p.IsActive = dto.IsActive;
    }
}
