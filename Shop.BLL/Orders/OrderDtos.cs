using System.ComponentModel.DataAnnotations;
using Shop.DAL.Entities;

namespace Shop.BLL.Orders;

public class OrderQuery
{
    [Range(1, 1_000_000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 10;
    public OrderStatus? Status { get; set; }
    public int? CustomerId { get; set; }
    public bool Desc { get; set; }   // за датою створення
}

public record OrderListItemDto(
    int Id, string Customer, DateTime CreatedAt, OrderStatus Status,
    int ItemCount, decimal Total);

public record OrderItemDto(
    int Id, int ProductId, string Product, int Quantity,
    decimal UnitPrice, decimal LineTotal);

public record OrderDetailsDto(
    int Id, int CustomerId, string Customer, DateTime CreatedAt,
    OrderStatus Status, List<OrderItemDto> Items, decimal Total);

// CustomerId вказує лише персонал; для клієнта він береться з токена
public record CreateOrderDto([Range(1, int.MaxValue)] int? CustomerId);

public record AddOrderItemDto(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 100)] int Quantity);

public record UpdateOrderItemDto([Range(1, 100)] int Quantity);
