using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Dtos;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll()
    {
        var products = await db.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync();
        return products.Select(p => p.ToDto()).ToList();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product == null) return NotFound();
        return product.ToDto();
    }

    [HttpPost]
    [ProducesResponseType<ProductDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDto>> Create(SaveProductDto dto)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            return UnknownCategory();

        if (await db.Products.AnyAsync(p => p.Sku == dto.Sku))
            return SkuConflict(dto.Sku);

        var product = new Product();
        dto.Apply(product);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product.ToDto());
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveProductDto dto)
    {
        var product = await db.Products.FindAsync(id);
        if (product == null) return NotFound();

        if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            return UnknownCategory();

        if (await db.Products.AnyAsync(p => p.Sku == dto.Sku && p.Id != id))
            return SkuConflict(dto.Sku);

        dto.Apply(product);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product == null) return NotFound();

        if (await db.OrderItems.AnyAsync(i => i.ProductId == id))
            return Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Не можна видалити товар, який є в замовленнях.");

        db.Products.Remove(product);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private ActionResult UnknownCategory()
    {
        ModelState.AddModelError(nameof(SaveProductDto.CategoryId), "Такої категорії не існує.");
        return ValidationProblem(ModelState);
    }

    private ObjectResult SkuConflict(string sku) =>
        Problem(statusCode: StatusCodes.Status409Conflict,
            detail: $"Товар з артикулом «{sku}» вже існує.");
}
