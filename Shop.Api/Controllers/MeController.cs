using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Dtos;
using Shop.Api.Errors;
using Shop.DAL.Data;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class MeController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeDto>> Get()
    {
        int userId = User.GetUserId();
        var user = await db.Users.AsNoTracking().Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new NotFoundException("Користувача не знайдено.");

        var profile = await db.Customers.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new CustomerDto(c.Id, c.FullName, c.Phone, c.DeliveryAddress))
            .FirstOrDefaultAsync();

        return new MeDto(user.Id, user.Email, user.Role.Name, profile);
    }

    [HttpGet("orders")]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetOrders([FromQuery] PageQuery query)
    {
        int userId = User.GetUserId();
        return await db.Orders.AsNoTracking()
            .Where(o => o.Customer.UserId == userId)
            .ToPageAsync(query.Page, query.PageSize, desc: true);
    }
}
