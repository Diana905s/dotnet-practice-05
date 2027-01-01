using Microsoft.EntityFrameworkCore;
using Shop.BLL.Common;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.BLL.Orders;

// Спільна логіка обробників замовлень
internal static class OrderSupport
{
    public static async Task<int> OwnCustomerIdAsync(AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        int userId = user.UserId;
        return await db.Customers.Where(c => c.UserId == userId)
                   .Select(c => (int?)c.Id).FirstOrDefaultAsync(ct)
               ?? throw new ForbiddenException("У користувача немає профілю клієнта.");
    }

    public static async Task CheckOwnerAsync(
        AppDbContext db, ICurrentUser user, int customerId, CancellationToken ct)
    {
        if (!user.IsStaff() && customerId != await OwnCustomerIdAsync(db, user, ct))
            throw new ForbiddenException("Це чуже замовлення.");
    }

    // Замовлення з позиціями; 404 якщо немає, 403 якщо чуже
    public static async Task<Order> FindAsync(
        AppDbContext db, ICurrentUser user, int id, CancellationToken ct)
    {
        var order = await db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id, ct)
            ?? throw new NotFoundException($"Замовлення {id} не знайдено.");
        await CheckOwnerAsync(db, user, order.CustomerId, ct);
        return order;
    }

    public static OrderItem FindItem(Order order, int lineId) =>
        order.Items.FirstOrDefault(i => i.Id == lineId)
        ?? throw new NotFoundException($"У замовленні {order.Id} немає позиції {lineId}.");

    public static void CheckEditable(Order order)
    {
        if (order.Status != OrderStatus.New)
            throw new ConflictException($"Позиції не можна змінювати у статусі {order.Status}.");
    }

    public static void CheckStatus(Order order, params OrderStatus[] allowed)
    {
        if (!allowed.Contains(order.Status))
            throw new ConflictException($"Дія неможлива для статусу {order.Status}.");
    }

    // Кількість у позиції не може перевищувати залишок на складі
    public static void CheckStock(Product product, int quantity)
    {
        if (quantity > product.Stock)
            throw new BusinessRuleException(
                $"Недостатньо товару «{product.Name}»: на складі {product.Stock}.");
    }

    public static async Task<OrderDetailsDto> DetailsAsync(AppDbContext db, int id, CancellationToken ct) =>
        await db.Orders.AsNoTracking()
            .Where(o => o.Id == id)
            .Select(o => new OrderDetailsDto(
                o.Id, o.CustomerId, o.Customer.FullName, o.CreatedAt, o.Status,
                o.Items.OrderBy(i => i.Id)
                    .Select(i => new OrderItemDto(
                        i.Id, i.ProductId, i.Product.Name, i.Quantity,
                        i.UnitPrice, i.UnitPrice * i.Quantity))
                    .ToList(),
                o.Items.Sum(i => i.UnitPrice * i.Quantity)))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException($"Замовлення {id} не знайдено.");

    public static Task<PagedResult<OrderListItemDto>> ToListPageAsync(
        this IQueryable<Order> orders, int page, int pageSize, bool desc, CancellationToken ct)
    {
        var sorted = desc
            ? orders.OrderByDescending(o => o.CreatedAt)
            : orders.OrderBy(o => o.CreatedAt);

        return sorted.ThenBy(o => o.Id)
            .Select(o => new OrderListItemDto(
                o.Id, o.Customer.FullName, o.CreatedAt, o.Status,
                o.Items.Count,
                o.Items.Sum(i => i.UnitPrice * i.Quantity)))
            .ToPagedResultAsync(page, pageSize, ct);
    }
}
