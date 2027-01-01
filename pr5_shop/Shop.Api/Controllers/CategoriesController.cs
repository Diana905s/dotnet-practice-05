using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll()
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        return categories.Select(c => c.ToDto()).ToList();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CategoryDto>> GetById(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category == null) return NotFound();
        return category.ToDto();
    }

    // Вкладений маршрут: товари однієї категорії
    [HttpGet("{id:int}/products")]
    [ProducesResponseType<List<ProductDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ProductDto>>> GetProducts(int id)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == id)) return NotFound();

        var products = await db.Products.AsNoTracking()
            .Where(p => p.CategoryId == id)
            .OrderBy(p => p.Price)
            .ToListAsync();
        return products.Select(p => p.ToDto()).ToList();
    }

    [HttpPost]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryDto>> Create(SaveCategoryDto dto)
    {
        if (await db.Categories.AnyAsync(c => c.Name == dto.Name))
            return NameConflict(dto.Name);

        var category = new Category();
        dto.Apply(category);
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category.ToDto());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveCategoryDto dto)
    {
        var category = await db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        if (await db.Categories.AnyAsync(c => c.Name == dto.Name && c.Id != id))
            return NameConflict(dto.Name);

        dto.Apply(category);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category == null) return NotFound();

        if (await db.Products.AnyAsync(p => p.CategoryId == id))
            return Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Не можна видалити категорію, у якій є товари.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private ObjectResult NameConflict(string name) =>
        Problem(statusCode: StatusCodes.Status409Conflict,
            detail: $"Категорія з назвою «{name}» вже існує.");
}
