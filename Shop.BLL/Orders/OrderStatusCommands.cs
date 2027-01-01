using MediatR;
using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Orders;

public record CreateOrderCommand(int? CustomerId) : IRequest<OrderDetailsDto>;
public record ConfirmOrderCommand(int Id) : IRequest<OrderDetailsDto>;
public record ShipOrderCommand(int Id) : IRequest<OrderDetailsDto>;
public record CancelOrderCommand(int Id) : IRequest<OrderDetailsDto>;

public class CreateOrderHandler(AppDbContext db, ICurrentUser currentUser, TimeProvider clock)
    : IRequestHandler<CreateOrderCommand, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        int customerId;
        if (currentUser.IsStaff())
        {
            customerId = request.CustomerId
                ?? throw new RequestValidationException("CustomerId", "Вкажіть клієнта.");
            if (!await db.Customers.AnyAsync(c => c.Id == customerId, ct))
                throw new NotFoundException($"Клієнта {customerId} не знайдено.");
        }
        else
        {
            customerId = await OrderSupport.OwnCustomerIdAsync(db, currentUser, ct);
        }

        var order = new Order
        {
            CustomerId = customerId,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
            Status = OrderStatus.New
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return await OrderSupport.DetailsAsync(db, order.Id, ct);
    }
}

public class ConfirmOrderHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<ConfirmOrderCommand, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(ConfirmOrderCommand request, CancellationToken ct)
    {
        var order = await OrderSupport.FindAsync(db, currentUser, request.Id, ct);
        OrderSupport.CheckStatus(order, OrderStatus.New);
        if (order.Items.Count == 0)
            throw new BusinessRuleException("Не можна підтвердити порожнє замовлення.");

        // Залишок міг зменшитися після додавання позиції, тому перевіряємо ще раз
        foreach (var item in order.Items)
        {
            OrderSupport.CheckStock(item.Product, item.Quantity);
            item.Product.Stock -= item.Quantity;
        }

        order.Status = OrderStatus.Confirmed;
        await db.SaveChangesAsync(ct);   // статус і залишки зберігаються разом
        return await OrderSupport.DetailsAsync(db, order.Id, ct);
    }
}

public class ShipOrderHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<ShipOrderCommand, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(ShipOrderCommand request, CancellationToken ct)
    {
        var order = await OrderSupport.FindAsync(db, currentUser, request.Id, ct);
        OrderSupport.CheckStatus(order, OrderStatus.Confirmed);

        order.Status = OrderStatus.Shipped;
        await db.SaveChangesAsync(ct);
        return await OrderSupport.DetailsAsync(db, order.Id, ct);
    }
}

public class CancelOrderHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<CancelOrderCommand, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(CancelOrderCommand request, CancellationToken ct)
    {
        var order = await OrderSupport.FindAsync(db, currentUser, request.Id, ct);
        OrderSupport.CheckStatus(order, OrderStatus.New, OrderStatus.Confirmed);

        // Повертаємо товар на склад лише якщо його вже списали
        if (order.Status == OrderStatus.Confirmed)
        {
            foreach (var item in order.Items)
                item.Product.Stock += item.Quantity;
        }

        order.Status = OrderStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        return await OrderSupport.DetailsAsync(db, order.Id, ct);
    }
}
