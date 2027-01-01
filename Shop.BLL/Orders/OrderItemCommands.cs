using MediatR;
using Shop.BLL.Common;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Orders;

public record AddOrderItemCommand(int OrderId, int ProductId, int Quantity) : IRequest<OrderItemDto>;
public record UpdateOrderItemCommand(int OrderId, int LineId, int Quantity) : IRequest;
public record DeleteOrderItemCommand(int OrderId, int LineId) : IRequest;

public class AddOrderItemHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<AddOrderItemCommand, OrderItemDto>
{
    public async Task<OrderItemDto> Handle(AddOrderItemCommand request, CancellationToken ct)
    {
        var order = await OrderSupport.FindAsync(db, currentUser, request.OrderId, ct);
        OrderSupport.CheckEditable(order);

        var product = await db.Products.FindAsync([request.ProductId], ct)
            ?? throw new NotFoundException($"Товар {request.ProductId} не знайдено.");
        if (!product.IsActive)
            throw new BusinessRuleException("Товар знятий з продажу.");
        if (order.Items.Any(i => i.ProductId == request.ProductId))
            throw new ConflictException("Цей товар уже є в замовленні, змініть кількість.");
        OrderSupport.CheckStock(product, request.Quantity);

        var item = new OrderItem
        {
            ProductId = product.Id,
            Quantity = request.Quantity,
            UnitPrice = product.Price   // ціна фіксується в момент додавання
        };
        order.Items.Add(item);
        await db.SaveChangesAsync(ct);

        return new OrderItemDto(item.Id, product.Id, product.Name,
            item.Quantity, item.UnitPrice, item.UnitPrice * item.Quantity);
    }
}

public class UpdateOrderItemHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<UpdateOrderItemCommand>
{
    public async Task Handle(UpdateOrderItemCommand request, CancellationToken ct)
    {
        var order = await OrderSupport.FindAsync(db, currentUser, request.OrderId, ct);
        var item = OrderSupport.FindItem(order, request.LineId);
        OrderSupport.CheckEditable(order);
        OrderSupport.CheckStock(item.Product, request.Quantity);

        item.Quantity = request.Quantity;
        await db.SaveChangesAsync(ct);
    }
}

public class DeleteOrderItemHandler(AppDbContext db, ICurrentUser currentUser)
    : IRequestHandler<DeleteOrderItemCommand>
{
    public async Task Handle(DeleteOrderItemCommand request, CancellationToken ct)
    {
        var order = await OrderSupport.FindAsync(db, currentUser, request.OrderId, ct);
        var item = OrderSupport.FindItem(order, request.LineId);
        OrderSupport.CheckEditable(order);

        db.OrderItems.Remove(item);
        await db.SaveChangesAsync(ct);
    }
}
