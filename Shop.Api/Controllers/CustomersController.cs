using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Dtos;
using Shop.Api.Errors;
using Shop.DAL.Data;

namespace Shop.Api.Controllers;

// Профілі клієнтів: лише читання, тільки для персоналу
[ApiController]
[Route("api/customers")]
[Authorize(Policy = Policies.StaffOnly)]
public class CustomersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<CustomerDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<CustomerDto>>> GetAll([FromQuery] PageQuery query)
    {
        int total = await db.Customers.CountAsync();
        var items = await db.Customers.AsNoTracking()
            .OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new CustomerDto(c.Id, c.FullName, c.Phone, c.DeliveryAddress))
            .ToListAsync();

        return new PagedResult<CustomerDto>(items, query.Page, query.PageSize, total);
    }

    [HttpGet("{id:int}/orders")]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetOrders(
        int id, [FromQuery] PageQuery query)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == id))
            throw new NotFoundException($"Клієнта {id} не знайдено.");

        return await db.Orders.AsNoTracking()
            .Where(o => o.CustomerId == id)
            .ToPageAsync(query.Page, query.PageSize, desc: true);
    }
}
