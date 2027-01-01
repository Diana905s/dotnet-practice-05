using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.DAL.Data;

namespace Shop.BLL.Orders;

public record GetOrdersQuery(OrderQuery Filter) : IRequest<PagedResult<OrderListItemDto>>;
public record GetOrderByIdQuery(int Id) : IRequest<OrderDetailsDto>;

public class GetOrdersHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetOrdersQuery, PagedResult<OrderListItemDto>>
{
    public Task<PagedResult<OrderListItemDto>> Handle(GetOrdersQuery request, CancellationToken ct)
    {
        var query = request.Filter;
        var orders = db.Orders.AsNoTracking();

        // Клієнт бачить лише свої замовлення, хоч би який customerId передав
        if (!currentUser.IsStaff())
        {
            int userId = currentUser.UserId;
            orders = orders.Where(o => o.Customer.UserId == userId);
        }
        else if (query.CustomerId != null)
        {
            orders = orders.Where(o => o.CustomerId == query.CustomerId);
        }

        if (query.Status != null)
            orders = orders.Where(o => o.Status == query.Status);

        return orders.ToListPageAsync(query.Page, query.PageSize, query.Desc, ct);
    }
}

public class GetOrderByIdHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetOrderByIdQuery, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(GetOrderByIdQuery request, CancellationToken ct)
    {
        var order = await OrderSupport.DetailsAsync(db, request.Id, ct);
        await OrderSupport.CheckOwnerAsync(db, currentUser, order.CustomerId, ct);
        return order;
    }
}
