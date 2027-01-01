using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Dtos;
using Shop.Api.Errors;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<ProductListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ProductListItemDto>>> GetAll([FromQuery] ProductQuery query)
    {
        var products = db.Products.AsNoTracking();

        // Фільтри
        if (query.CategoryId != null)
            products = products.Where(p => p.CategoryId == query.CategoryId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim().ToLower();
            products = products.Where(p => p.Name.ToLower().Contains(search));
        }

        int total = await products.CountAsync();

        // Сортування (Id - щоб порядок між сторінками був сталим)
        var sorted = (query.SortBy, query.Desc) switch
        {
            ("price", false) => products.OrderBy(p => p.Price),
            ("price", true) => products.OrderByDescending(p => p.Price),
            (_, true) => products.OrderByDescending(p => p.Name),
            _ => products.OrderBy(p => p.Name)
        };

        // Сторінка та проєкція одразу в DTO
        var items = await sorted.ThenBy(p => p.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new ProductListItemDto(
                p.Id, p.Category.Name, p.Sku, p.Name, p.Price, p.Stock))
            .ToListAsync();

        return new PagedResult<ProductListItemDto>(items, query.Page, query.PageSize, total);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<ProductDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetailsDto>> GetById(int id) =>
        await FindDetails(id);

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProductDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDetailsDto>> Create(SaveProductDto dto)
    {
        await CheckCategory(dto.CategoryId);
        if (await db.Products.AnyAsync(p => p.Sku == dto.Sku))
            throw SkuConflict(dto.Sku);

        var product = new Product();
        dto.Apply(product);
        db.Products.Add(product);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, await FindDetails(product.Id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveProductDto dto)
    {
        var product = await db.Products.FindAsync(id) ?? throw ProductNotFound(id);
        await CheckCategory(dto.CategoryId);
        if (await db.Products.AnyAsync(p => p.Sku == dto.Sku && p.Id != id))
            throw SkuConflict(dto.Sku);

        dto.Apply(product);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FindAsync(id) ?? throw ProductNotFound(id);
        if (await db.OrderItems.AnyAsync(i => i.ProductId == id))
            throw new ConflictException("Не можна видалити товар, який є в замовленнях.");

        db.Products.Remove(product);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<ProductDetailsDto> FindDetails(int id) =>
        await db.Products.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductDetailsDto(
                p.Id, p.CategoryId, p.Category.Name, p.Sku, p.Name,
                p.Description, p.Price, p.Stock, p.IsActive))
            .FirstOrDefaultAsync()
        ?? throw ProductNotFound(id);

    private async Task CheckCategory(int categoryId)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId))
            throw new NotFoundException($"Категорію {categoryId} не знайдено.");
    }

    private static NotFoundException ProductNotFound(int id) =>
        new($"Товар {id} не знайдено.");

    private static ConflictException SkuConflict(string sku) =>
        new($"Товар з артикулом «{sku}» вже існує.");
}
