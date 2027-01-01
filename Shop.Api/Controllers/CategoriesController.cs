using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Auth;
using Shop.BLL.Common;
using Shop.BLL.Categories;
using Shop.BLL.Products;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<List<CategoryDto>>(200)]
    public async Task<ActionResult<List<CategoryDto>>> GetAll(CancellationToken ct) =>
        await mediator.Send(new GetCategoriesQuery(), ct);

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<CategoryDto>(200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<CategoryDto>> GetById(int id, CancellationToken ct) =>
        await mediator.Send(new GetCategoryByIdQuery(id), ct);

    [HttpGet("{id:int}/products")]
    [AllowAnonymous]
    [ProducesResponseType<List<ProductDto>>(200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<List<ProductDto>>> GetProducts(int id, CancellationToken ct) =>
        await mediator.Send(new GetCategoryProductsQuery(id), ct);

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<CategoryDto>(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<CategoryDto>> Create(SaveCategoryDto dto, CancellationToken ct)
    {
        var category = await mediator.Send(new CreateCategoryCommand(dto), ct);
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(int id, SaveCategoryDto dto, CancellationToken ct)
    {
        await mediator.Send(new UpdateCategoryCommand(id, dto), ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(204)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await mediator.Send(new DeleteCategoryCommand(id), ct);
        return NoContent();
    }
}
