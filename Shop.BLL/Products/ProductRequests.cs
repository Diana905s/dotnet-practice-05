using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Products;

public record GetProductsQuery(ProductQuery Filter) : IRequest<PagedResult<ProductListItemDto>>;
public record GetProductByIdQuery(int Id) : IRequest<ProductDetailsDto>;
public record CreateProductCommand(SaveProductDto Data) : IRequest<ProductDetailsDto>;
public record UpdateProductCommand(int Id, SaveProductDto Data) : IRequest;
public record DeleteProductCommand(int Id) : IRequest;

internal static class ProductRules
{
    public static NotFoundException NotFound(int id) => new($"Товар {id} не знайдено.");

    public static async Task<ProductDetailsDto> DetailsAsync(AppDbContext db, int id, CancellationToken ct) =>
        await db.Products.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProductDetailsDto(
                p.Id, p.CategoryId, p.Category.Name, p.Sku, p.Name,
                p.Description, p.Price, p.Stock, p.IsActive))
            .FirstOrDefaultAsync(ct)
        ?? throw NotFound(id);

    // Категорія має існувати, а артикул бути вільним
    public static async Task CheckAsync(AppDbContext db, SaveProductDto data, int? id, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == data.CategoryId, ct))
            throw new NotFoundException($"Категорію {data.CategoryId} не знайдено.");
        if (await db.Products.AnyAsync(p => p.Sku == data.Sku && p.Id != id, ct))
            throw new ConflictException($"Товар з артикулом «{data.Sku}» вже існує.");
    }
}

public class GetProductsHandler(AppDbContext db)
    : IRequestHandler<GetProductsQuery, PagedResult<ProductListItemDto>>
{
    public async Task<PagedResult<ProductListItemDto>> Handle(GetProductsQuery request, CancellationToken ct)
    {
        var query = request.Filter;
        var products = db.Products.AsNoTracking();

        if (query.CategoryId != null)
            products = products.Where(p => p.CategoryId == query.CategoryId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim().ToLower();
            products = products.Where(p => p.Name.ToLower().Contains(search));
        }

        var sorted = (query.SortBy, query.Desc) switch
        {
            ("price", false) => products.OrderBy(p => p.Price),
            ("price", true) => products.OrderByDescending(p => p.Price),
            (_, true) => products.OrderByDescending(p => p.Name),
            _ => products.OrderBy(p => p.Name)
        };

        return await sorted.ThenBy(p => p.Id)
            .Select(p => new ProductListItemDto(
                p.Id, p.Category.Name, p.Sku, p.Name, p.Price, p.Stock))
            .ToPagedResultAsync(query.Page, query.PageSize, ct);
    }
}

public class GetProductByIdHandler(AppDbContext db) : IRequestHandler<GetProductByIdQuery, ProductDetailsDto>
{
    public Task<ProductDetailsDto> Handle(GetProductByIdQuery request, CancellationToken ct) =>
        ProductRules.DetailsAsync(db, request.Id, ct);
}

public class CreateProductHandler(AppDbContext db) : IRequestHandler<CreateProductCommand, ProductDetailsDto>
{
    public async Task<ProductDetailsDto> Handle(CreateProductCommand request, CancellationToken ct)
    {
        await ProductRules.CheckAsync(db, request.Data, null, ct);

        var product = new Product();
        request.Data.Apply(product);
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return await ProductRules.DetailsAsync(db, product.Id, ct);
    }
}

public class UpdateProductHandler(AppDbContext db) : IRequestHandler<UpdateProductCommand>
{
    public async Task Handle(UpdateProductCommand request, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([request.Id], ct)
            ?? throw ProductRules.NotFound(request.Id);
        await ProductRules.CheckAsync(db, request.Data, request.Id, ct);

        request.Data.Apply(product);
        await db.SaveChangesAsync(ct);
    }
}

public class DeleteProductHandler(AppDbContext db) : IRequestHandler<DeleteProductCommand>
{
    public async Task Handle(DeleteProductCommand request, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([request.Id], ct)
            ?? throw ProductRules.NotFound(request.Id);
        if (await db.OrderItems.AnyAsync(i => i.ProductId == request.Id, ct))
            throw new ConflictException("Не можна видалити товар, який є в замовленнях.");

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
    }
}
