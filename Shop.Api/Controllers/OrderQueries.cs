using Microsoft.EntityFrameworkCore;
using Shop.Api.Dtos;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

// Спільний запит списку замовлень для кількох контролерів
public static class OrderQueries
{
    public static async Task<PagedResult<OrderListItemDto>> ToPageAsync(
        this IQueryable<Order> orders, int page, int pageSize, bool desc)
    {
        int total = await orders.CountAsync();
        var sorted = desc
            ? orders.OrderByDescending(o => o.CreatedAt)
            : orders.OrderBy(o => o.CreatedAt);

        var items = await sorted.ThenBy(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderListItemDto(
                o.Id, o.Customer.FullName, o.CreatedAt, o.Status,
                o.Items.Count,
                o.Items.Sum(i => i.UnitPrice * i.Quantity)))
            .ToListAsync();

        return new PagedResult<OrderListItemDto>(items, page, pageSize, total);
    }
}
