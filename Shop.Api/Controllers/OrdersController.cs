using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Auth;
using Shop.BLL.Common;
using Shop.BLL.Orders;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
[ProducesResponseType(401)]
[ProducesResponseType(403)]
public class OrdersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(200)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetAll(
        [FromQuery] OrderQuery query, CancellationToken ct) =>
        await mediator.Send(new GetOrdersQuery(query), ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<OrderDetailsDto>(200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<OrderDetailsDto>> GetById(int id, CancellationToken ct) =>
        await mediator.Send(new GetOrderByIdQuery(id), ct);

    [HttpPost]
    [ProducesResponseType<OrderDetailsDto>(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<OrderDetailsDto>> Create(CreateOrderDto dto, CancellationToken ct)
    {
        var order = await mediator.Send(new CreateOrderCommand(dto.CustomerId), ct);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpPost("{id:int}/items")]
    [ProducesResponseType<OrderItemDto>(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    [ProducesResponseType(422)]
    public async Task<ActionResult<OrderItemDto>> AddItem(int id, AddOrderItemDto dto, CancellationToken ct)
    {
        var item = await mediator.Send(new AddOrderItemCommand(id, dto.ProductId, dto.Quantity), ct);
        return CreatedAtAction(nameof(GetById), new { id }, item);
    }

    [HttpPut("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    [ProducesResponseType(422)]
    public async Task<IActionResult> UpdateItem(
        int id, int lineId, UpdateOrderItemDto dto, CancellationToken ct)
    {
        await mediator.Send(new UpdateOrderItemCommand(id, lineId, dto.Quantity), ct);
        return NoContent();
    }

    [HttpDelete("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> DeleteItem(int id, int lineId, CancellationToken ct)
    {
        await mediator.Send(new DeleteOrderItemCommand(id, lineId), ct);
        return NoContent();
    }

    [HttpPost("{id:int}/confirm")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType<OrderDetailsDto>(200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    [ProducesResponseType(422)]
    public async Task<ActionResult<OrderDetailsDto>> Confirm(int id, CancellationToken ct) =>
        await mediator.Send(new ConfirmOrderCommand(id), ct);

    [HttpPost("{id:int}/ship")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType<OrderDetailsDto>(200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<OrderDetailsDto>> Ship(int id, CancellationToken ct) =>
        await mediator.Send(new ShipOrderCommand(id), ct);

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType<OrderDetailsDto>(200)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<OrderDetailsDto>> Cancel(int id, CancellationToken ct) =>
        await mediator.Send(new CancelOrderCommand(id), ct);
}
