using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Users;

public record GetUsersQuery(PageQuery Paging) : IRequest<PagedResult<UserDto>>;
public record ChangeUserRoleCommand(int Id, string Role) : IRequest;

public class GetUsersHandler(AppDbContext db) : IRequestHandler<GetUsersQuery, PagedResult<UserDto>>
{
    public Task<PagedResult<UserDto>> Handle(GetUsersQuery request, CancellationToken ct) =>
        db.Users.AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new UserDto(u.Id, u.Email, u.Role.Name, u.IsActive))
            .ToPagedResultAsync(request.Paging.Page, request.Paging.PageSize, ct);
}

public class ChangeUserRoleHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<ChangeUserRoleCommand>
{
    public async Task Handle(ChangeUserRoleCommand request, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([request.Id], ct)
            ?? throw new NotFoundException($"Користувача {request.Id} не знайдено.");
        if (request.Id == currentUser.UserId && request.Role != RoleNames.Admin)
            throw new ConflictException("Не можна забрати роль Admin у самого себе.");

        user.Role = await db.Roles.SingleAsync(r => r.Name == request.Role, ct);
        await db.SaveChangesAsync(ct);
    }
}
