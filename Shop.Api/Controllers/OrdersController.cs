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
[Route("api/orders")]
[Authorize]
public class OrdersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<PagedResult<OrderListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<OrderListItemDto>>> GetAll([FromQuery] OrderQuery query)
    {
        var orders = db.Orders.AsNoTracking();

        // Клієнт бачить лише свої замовлення, хоч би який customerId передав
        if (!User.IsStaff())
        {
            int userId = User.GetUserId();
            orders = orders.Where(o => o.Customer.UserId == userId);
        }
        else if (query.CustomerId != null)
        {
            orders = orders.Where(o => o.CustomerId == query.CustomerId);
        }

        if (query.Status != null)
            orders = orders.Where(o => o.Status == query.Status);

        return await orders.ToPageAsync(query.Page, query.PageSize, query.Desc);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsDto>> GetById(int id)
    {
        var order = await FindDetails(id);
        await CheckOwner(order.CustomerId);
        return order;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDetailsDto>> Create(CreateOrderDto dto)
    {
        int customerId;
        if (User.IsStaff())
        {
            if (dto.CustomerId == null)
            {
                ModelState.AddModelError(nameof(dto.CustomerId), "Вкажіть клієнта.");
                return ValidationProblem(ModelState);
            }
            customerId = dto.CustomerId.Value;
            if (!await db.Customers.AnyAsync(c => c.Id == customerId))
                throw new NotFoundException($"Клієнта {customerId} не знайдено.");
        }
        else
        {
            customerId = await OwnCustomerId();
        }

        var order = new Order
        {
            CustomerId = customerId,
            CreatedAt = DateTime.UtcNow,
            Status = OrderStatus.New
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, await FindDetails(order.Id));
    }

    [HttpPost("{id:int}/items")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<OrderItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderItemDto>> AddItem(int id, AddOrderItemDto dto)
    {
        var order = await FindOrder(id);
        CheckEditable(order);

        var product = await db.Products.FindAsync(dto.ProductId)
            ?? throw new NotFoundException($"Товар {dto.ProductId} не знайдено.");
        if (!product.IsActive)
            throw new BusinessRuleException("Товар знятий з продажу.");
        if (order.Items.Any(i => i.ProductId == dto.ProductId))
            throw new ConflictException("Цей товар уже є в замовленні, змініть кількість.");

        var item = new OrderItem
        {
            ProductId = product.Id,
            Quantity = dto.Quantity,
            UnitPrice = product.Price   // ціна фіксується в момент додавання
        };
        order.Items.Add(item);
        await db.SaveChangesAsync();

        var result = new OrderItemDto(item.Id, product.Id, product.Name,
            item.Quantity, item.UnitPrice, item.UnitPrice * item.Quantity);
        return CreatedAtAction(nameof(GetById), new { id }, result);
    }

    [HttpPut("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateItem(int id, int lineId, UpdateOrderItemDto dto)
    {
        var order = await FindOrder(id);
        var item = FindItem(order, lineId);
        CheckEditable(order);

        item.Quantity = dto.Quantity;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}/items/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteItem(int id, int lineId)
    {
        var order = await FindOrder(id);
        var item = FindItem(order, lineId);
        CheckEditable(order);

        db.OrderItems.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("{id:int}/confirm")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderDetailsDto>> Confirm(int id)
    {
        var order = await FindOrder(id);
        CheckStatus(order, OrderStatus.New);
        if (order.Items.Count == 0)
            throw new BusinessRuleException("Не можна підтвердити порожнє замовлення.");

        return await SetStatus(order, OrderStatus.Confirmed);
    }

    [HttpPost("{id:int}/ship")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDetailsDto>> Ship(int id)
    {
        var order = await FindOrder(id);
        CheckStatus(order, OrderStatus.Confirmed);
        return await SetStatus(order, OrderStatus.Shipped);
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<OrderDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderDetailsDto>> Cancel(int id)
    {
        var order = await FindOrder(id);
        CheckStatus(order, OrderStatus.New, OrderStatus.Confirmed);
        return await SetStatus(order, OrderStatus.Cancelled);
    }

    // Завантажує замовлення і одразу перевіряє, чи має користувач на нього право
    private async Task<Order> FindOrder(int id)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id)
            ?? throw new NotFoundException($"Замовлення {id} не знайдено.");
        await CheckOwner(order.CustomerId);
        return order;
    }

    // Профіль клієнта визначається за користувачем з токена
    private async Task<int> OwnCustomerId()
    {
        int userId = User.GetUserId();
        return await db.Customers.Where(c => c.UserId == userId)
                   .Select(c => (int?)c.Id).FirstOrDefaultAsync()
               ?? throw new ForbiddenException("У користувача немає профілю клієнта.");
    }

    private async Task CheckOwner(int customerId)
    {
        if (!User.IsStaff() && customerId != await OwnCustomerId())
            throw new ForbiddenException("Це чуже замовлення.");
    }

    // Позиція чужого замовлення теж вважається "не знайденою"
    private static OrderItem FindItem(Order order, int lineId) =>
        order.Items.FirstOrDefault(i => i.Id == lineId)
        ?? throw new NotFoundException($"У замовленні {order.Id} немає позиції {lineId}.");

    private static void CheckEditable(Order order)
    {
        if (order.Status != OrderStatus.New)
            throw new ConflictException($"Позиції не можна змінювати у статусі {order.Status}.");
    }

    private static void CheckStatus(Order order, params OrderStatus[] allowed)
    {
        if (!allowed.Contains(order.Status))
            throw new ConflictException($"Дія неможлива для статусу {order.Status}.");
    }

    private async Task<OrderDetailsDto> SetStatus(Order order, OrderStatus status)
    {
        order.Status = status;
        await db.SaveChangesAsync();
        return await FindDetails(order.Id);
    }

    private async Task<OrderDetailsDto> FindDetails(int id) =>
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
            .FirstOrDefaultAsync()
        ?? throw new NotFoundException($"Замовлення {id} не знайдено.");
}
