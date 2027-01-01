using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Auth;
using Shop.BLL.Common;
using Shop.BLL.Customers;
using Shop.BLL.Orders;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Policy = Policies.StaffOnly)]
[ProducesResponseType(401)]
[ProducesResponseType(403)]
public class CustomersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<CustomerDto>>(200)]
    public async Task<ActionResult<PagedResult<CustomerDto>>> GetAll(
        [FromQuery] PageQuery query, CancellationToken ct) =>
        await mediator.Send(new GetCustomersQuery(query), ct);

    [HttpGet("{id:int}/orders")]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetOrders(
        int id, [FromQuery] PageQuery query, CancellationToken ct) =>
        await mediator.Send(new GetCustomerOrdersQuery(id, query), ct);
}
