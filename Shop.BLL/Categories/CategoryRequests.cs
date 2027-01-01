using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Products;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Categories;

public record GetCategoriesQuery : IRequest<List<CategoryDto>>;
public record GetCategoryByIdQuery(int Id) : IRequest<CategoryDto>;
public record GetCategoryProductsQuery(int Id) : IRequest<List<ProductDto>>;
public record CreateCategoryCommand(SaveCategoryDto Data) : IRequest<CategoryDto>;
public record UpdateCategoryCommand(int Id, SaveCategoryDto Data) : IRequest;
public record DeleteCategoryCommand(int Id) : IRequest;

internal static class CategoryErrors
{
    public static NotFoundException NotFound(int id) => new($"Категорію {id} не знайдено.");
    public static ConflictException NameTaken(string name) => new($"Категорія з назвою «{name}» вже існує.");
}

public class GetCategoriesHandler(AppDbContext db) : IRequestHandler<GetCategoriesQuery, List<CategoryDto>>
{
    public async Task<List<CategoryDto>> Handle(GetCategoriesQuery request, CancellationToken ct)
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        return categories.Select(c => c.ToDto()).ToList();
    }
}

public class GetCategoryByIdHandler(AppDbContext db) : IRequestHandler<GetCategoryByIdQuery, CategoryDto>
{
    public async Task<CategoryDto> Handle(GetCategoryByIdQuery request, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([request.Id], ct)
            ?? throw CategoryErrors.NotFound(request.Id);
        return category.ToDto();
    }
}

public class GetCategoryProductsHandler(AppDbContext db)
    : IRequestHandler<GetCategoryProductsQuery, List<ProductDto>>
{
    public async Task<List<ProductDto>> Handle(GetCategoryProductsQuery request, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.Id, ct))
            throw CategoryErrors.NotFound(request.Id);

        var products = await db.Products.AsNoTracking()
            .Where(p => p.CategoryId == request.Id)
            .OrderBy(p => p.Price)
            .ToListAsync(ct);
        return products.Select(p => p.ToDto()).ToList();
    }
}

public class CreateCategoryHandler(AppDbContext db) : IRequestHandler<CreateCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(CreateCategoryCommand request, CancellationToken ct)
    {
        if (await db.Categories.AnyAsync(c => c.Name == request.Data.Name, ct))
            throw CategoryErrors.NameTaken(request.Data.Name);

        var category = new Category();
        request.Data.Apply(category);
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);
        return category.ToDto();
    }
}

public class UpdateCategoryHandler(AppDbContext db) : IRequestHandler<UpdateCategoryCommand>
{
    public async Task Handle(UpdateCategoryCommand request, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([request.Id], ct)
            ?? throw CategoryErrors.NotFound(request.Id);
        if (await db.Categories.AnyAsync(c => c.Name == request.Data.Name && c.Id != request.Id, ct))
            throw CategoryErrors.NameTaken(request.Data.Name);

        request.Data.Apply(category);
        await db.SaveChangesAsync(ct);
    }
}

public class DeleteCategoryHandler(AppDbContext db) : IRequestHandler<DeleteCategoryCommand>
{
    public async Task Handle(DeleteCategoryCommand request, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([request.Id], ct)
            ?? throw CategoryErrors.NotFound(request.Id);
        if (await db.Products.AnyAsync(p => p.CategoryId == request.Id, ct))
            throw new ConflictException("Не можна видалити категорію, у якій є товари.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);
    }
}
