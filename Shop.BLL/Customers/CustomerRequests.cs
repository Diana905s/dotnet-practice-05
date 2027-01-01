using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.BLL.Orders;
using Shop.DAL.Data;

namespace Shop.BLL.Customers;

public record GetMeQuery : IRequest<MeDto>;
public record GetMyOrdersQuery(PageQuery Paging) : IRequest<PagedResult<OrderListItemDto>>;
public record GetCustomersQuery(PageQuery Paging) : IRequest<PagedResult<CustomerDto>>;
public record GetCustomerOrdersQuery(int Id, PageQuery Paging) : IRequest<PagedResult<OrderListItemDto>>;

public class GetMeHandler(AppDbContext db, ICurrentUser currentUser) : IRequestHandler<GetMeQuery, MeDto>
{
    public async Task<MeDto> Handle(GetMeQuery request, CancellationToken ct)
    {
        int userId = currentUser.UserId;
        var user = await db.Users.AsNoTracking().Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Користувача не знайдено.");

        var profile = await db.Customers.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new CustomerDto(c.Id, c.FullName, c.Phone, c.DeliveryAddress))
            .FirstOrDefaultAsync(ct);

        return new MeDto(user.Id, user.Email, user.Role.Name, profile);
    }
}

public class GetMyOrdersHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetMyOrdersQuery, PagedResult<OrderListItemDto>>
{
    public Task<PagedResult<OrderListItemDto>> Handle(GetMyOrdersQuery request, CancellationToken ct)
    {
        int userId = currentUser.UserId;
        return db.Orders.AsNoTracking()
            .Where(o => o.Customer.UserId == userId)
            .ToListPageAsync(request.Paging.Page, request.Paging.PageSize, true, ct);
    }
}

public class GetCustomersHandler(AppDbContext db)
    : IRequestHandler<GetCustomersQuery, PagedResult<CustomerDto>>
{
    public Task<PagedResult<CustomerDto>> Handle(GetCustomersQuery request, CancellationToken ct) =>
        db.Customers.AsNoTracking()
            .OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Select(c => new CustomerDto(c.Id, c.FullName, c.Phone, c.DeliveryAddress))
            .ToPagedResultAsync(request.Paging.Page, request.Paging.PageSize, ct);
}

public class GetCustomerOrdersHandler(AppDbContext db)
    : IRequestHandler<GetCustomerOrdersQuery, PagedResult<OrderListItemDto>>
{
    public async Task<PagedResult<OrderListItemDto>> Handle(GetCustomerOrdersQuery request, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == request.Id, ct))
            throw new NotFoundException($"Клієнта {request.Id} не знайдено.");

        return await db.Orders.AsNoTracking()
            .Where(o => o.CustomerId == request.Id)
            .ToListPageAsync(request.Paging.Page, request.Paging.PageSize, true, ct);
    }
}
