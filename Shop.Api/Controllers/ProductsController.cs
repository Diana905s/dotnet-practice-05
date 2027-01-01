using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Auth;
using Shop.BLL.Common;
using Shop.BLL.Products;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<ProductListItemDto>>(200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<PagedResult<ProductListItemDto>>> GetAll(
        [FromQuery] ProductQuery query, CancellationToken ct) =>
        await mediator.Send(new GetProductsQuery(query), ct);

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<ProductDetailsDto>(200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ProductDetailsDto>> GetById(int id, CancellationToken ct) =>
        await mediator.Send(new GetProductByIdQuery(id), ct);

    [HttpPost]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType<ProductDetailsDto>(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<ProductDetailsDto>> Create(SaveProductDto dto, CancellationToken ct)
    {
        var product = await mediator.Send(new CreateProductCommand(dto), ct);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.AdminOnly)]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Update(int id, SaveProductDto dto, CancellationToken ct)
    {
        await mediator.Send(new UpdateProductCommand(id, dto), ct);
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
        await mediator.Send(new DeleteProductCommand(id), ct);
        return NoContent();
    }
}
