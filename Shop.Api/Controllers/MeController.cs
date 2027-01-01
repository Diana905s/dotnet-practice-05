using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Auth;
using Shop.BLL.Common;
using Shop.BLL.Customers;
using Shop.BLL.Orders;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class MeController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<MeDto>(200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<MeDto>> Get(CancellationToken ct) =>
        await mediator.Send(new GetMeQuery(), ct);

    [HttpGet("orders")]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(200)]
    [ProducesResponseType(401)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetOrders(
        [FromQuery] PageQuery query, CancellationToken ct) =>
        await mediator.Send(new GetMyOrdersQuery(query), ct);
}
