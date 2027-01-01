using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Auth;
using Shop.BLL.Common;
using Shop.BLL.Users;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = Policies.AdminOnly)]
[ProducesResponseType(401)]
[ProducesResponseType(403)]
public class UsersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<UserDto>>(200)]
    public async Task<ActionResult<PagedResult<UserDto>>> GetAll(
        [FromQuery] PageQuery query, CancellationToken ct) =>
        await mediator.Send(new GetUsersQuery(query), ct);

    [HttpPut("{id:int}/role")]
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> ChangeRole(int id, ChangeRoleDto dto, CancellationToken ct)
    {
        await mediator.Send(new ChangeUserRoleCommand(id, dto.Role), ct);
        return NoContent();
    }
}
