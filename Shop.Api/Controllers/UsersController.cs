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
[Route("api/users")]
[Authorize(Policy = Policies.AdminOnly)]
public class UsersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<UserDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<UserDto>>> GetAll([FromQuery] PageQuery query)
    {
        int total = await db.Users.CountAsync();
        var items = await db.Users.AsNoTracking()
            .OrderBy(u => u.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserDto(u.Id, u.Email, u.Role.Name, u.IsActive))
            .ToListAsync();

        return new PagedResult<UserDto>(items, query.Page, query.PageSize, total);
    }

    [HttpPut("{id:int}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeRole(int id, ChangeRoleDto dto)
    {
        var user = await db.Users.FindAsync(id)
            ?? throw new NotFoundException($"Користувача {id} не знайдено.");

        if (id == User.GetUserId() && dto.Role != RoleNames.Admin)
            throw new ConflictException("Не можна забрати роль Admin у самого себе.");

        user.Role = await db.Roles.SingleAsync(r => r.Name == dto.Role);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
