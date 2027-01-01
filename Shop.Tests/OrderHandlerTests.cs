using Moq;
using Shop.BLL.Common;
using Shop.BLL.Orders;
using Shop.DAL.Entities;

namespace Shop.Tests;

public class OrderHandlerTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    // ---------- допоміжні методи ----------

    private static ICurrentUser User(int id, string role)
    {
        var user = new Mock<ICurrentUser>();
        user.Setup(u => u.UserId).Returns(id);
        user.Setup(u => u.Role).Returns(role);
        return user.Object;
    }

    private static ICurrentUser Staff() => User(999, RoleNames.Staff);

    private Customer AddCustomer(string email)
    {
        var role = _db.Context.Roles.Single(r => r.Name == RoleNames.Customer);
        var customer = new Customer
        {
            FullName = email,
            User = new User { Email = email, PasswordHash = "-", Role = role }
        };
        _db.Context.Customers.Add(customer);
        _db.Context.SaveChanges();
        return customer;
    }

    private Product AddProduct(int stock)
    {
        var product = new Product
        {
            Sku = "T-001", Name = "Тестовий товар", Price = 100m, Stock = stock,
            Category = new Category { Name = "Тест" }
        };
        _db.Context.Products.Add(product);
        _db.Context.SaveChanges();
        return product;
    }

    private Order AddOrder(
        Customer customer, Product? product = null, int quantity = 0,
        OrderStatus status = OrderStatus.New)
    {
        var order = new Order
        {
            Customer = customer, Status = status, CreatedAt = new DateTime(2027, 1, 1)
        };
        if (product != null)
            order.Items.Add(new OrderItem { Product = product, Quantity = quantity, UnitPrice = product.Price });
        _db.Context.Orders.Add(order);
        _db.Context.SaveChanges();
        return order;
    }

    // Читаємо саме з бази, а не з пам'яті контексту
    private int StockInDb(int productId)
    {
        _db.Context.ChangeTracker.Clear();
        return _db.Context.Products.Single(p => p.Id == productId).Stock;
    }

    // ---------- додавання позиції ----------

    [Fact]
    public async Task AddOrderItem_ValidQuantity_AddsItem()
    {
        var product = AddProduct(stock: 5);
        var order = AddOrder(AddCustomer("a@test.com"));
        var handler = new AddOrderItemHandler(_db.Context, Staff());

        var item = await handler.Handle(
            new AddOrderItemCommand(order.Id, product.Id, 2), CancellationToken.None);

        Assert.Equal(200m, item.LineTotal);
        _db.Context.ChangeTracker.Clear();
        Assert.Single(_db.Context.OrderItems);
    }

    [Fact]
    public async Task AddOrderItem_OrderNotFound_Throws()
    {
        var product = AddProduct(stock: 5);
        var handler = new AddOrderItemHandler(_db.Context, Staff());

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new AddOrderItemCommand(12345, product.Id, 1), CancellationToken.None));
    }

    [Fact]
    public async Task AddOrderItem_QuantityAboveStock_Throws()
    {
        var product = AddProduct(stock: 5);
        var order = AddOrder(AddCustomer("a@test.com"));
        var handler = new AddOrderItemHandler(_db.Context, Staff());

        await Assert.ThrowsAsync<BusinessRuleException>(() => handler.Handle(
            new AddOrderItemCommand(order.Id, product.Id, 6), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateOrderItem_QuantityAboveStock_Throws()
    {
        var product = AddProduct(stock: 5);
        var order = AddOrder(AddCustomer("a@test.com"), product, quantity: 1);
        var handler = new UpdateOrderItemHandler(_db.Context, Staff());

        await Assert.ThrowsAsync<BusinessRuleException>(() => handler.Handle(
            new UpdateOrderItemCommand(order.Id, order.Items[0].Id, 6), CancellationToken.None));
    }

    // ---------- підтвердження та скасування ----------

    [Fact]
    public async Task ConfirmOrder_Success_DecreasesStock()
    {
        var product = AddProduct(stock: 5);
        var order = AddOrder(AddCustomer("a@test.com"), product, quantity: 2);
        var handler = new ConfirmOrderHandler(_db.Context, Staff());

        var result = await handler.Handle(new ConfirmOrderCommand(order.Id), CancellationToken.None);

        Assert.Equal(OrderStatus.Confirmed, result.Status);
        Assert.Equal(3, StockInDb(product.Id));
    }

    [Fact]
    public async Task ConfirmOrder_OrderNotFound_Throws()
    {
        var handler = new ConfirmOrderHandler(_db.Context, Staff());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new ConfirmOrderCommand(12345), CancellationToken.None));
    }

    [Fact]
    public async Task ConfirmOrder_EmptyOrder_Throws()
    {
        var order = AddOrder(AddCustomer("a@test.com"));
        var handler = new ConfirmOrderHandler(_db.Context, Staff());

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            handler.Handle(new ConfirmOrderCommand(order.Id), CancellationToken.None));
    }

    [Theory]
    [InlineData(OrderStatus.Confirmed, 7)]   // товар повертається на склад
    [InlineData(OrderStatus.New, 5)]         // залишок не змінюється
    public async Task CancelOrder_RestoresStockOnlyIfConfirmed(OrderStatus status, int expectedStock)
    {
        var product = AddProduct(stock: 5);
        var order = AddOrder(AddCustomer("a@test.com"), product, quantity: 2, status);
        var handler = new CancelOrderHandler(_db.Context, Staff());

        await handler.Handle(new CancelOrderCommand(order.Id), CancellationToken.None);

        Assert.Equal(expectedStock, StockInDb(product.Id));
    }

    // ---------- створення: час береться з TimeProvider ----------

    [Fact]
    public async Task CreateOrder_UsesTimeFromProvider()
    {
        var customer = AddCustomer("a@test.com");
        var now = new DateTimeOffset(2027, 3, 8, 12, 0, 0, TimeSpan.Zero);
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(now);
        var handler = new CreateOrderHandler(_db.Context, Staff(), clock.Object);

        var order = await handler.Handle(new CreateOrderCommand(customer.Id), CancellationToken.None);

        Assert.Equal(now.UtcDateTime, order.CreatedAt);
    }

    // ---------- список замовлень ----------

    [Fact]
    public async Task GetOrders_Customer_SeesOnlyOwn()
    {
        var first = AddCustomer("a@test.com");
        var second = AddCustomer("b@test.com");
        AddOrder(first);
        AddOrder(second);
        var handler = new GetOrdersHandler(_db.Context, User(first.UserId!.Value, RoleNames.Customer));

        // Навіть якщо клієнт просить чужий customerId
        var page = await handler.Handle(
            new GetOrdersQuery(new OrderQuery { CustomerId = second.Id }), CancellationToken.None);

        Assert.Equal("a@test.com", Assert.Single(page.Items).Customer);
    }

    [Fact]
    public async Task GetOrders_Staff_SeesAll()
    {
        AddOrder(AddCustomer("a@test.com"));
        AddOrder(AddCustomer("b@test.com"));
        var handler = new GetOrdersHandler(_db.Context, Staff());

        var page = await handler.Handle(new GetOrdersQuery(new OrderQuery()), CancellationToken.None);

        Assert.Equal(2, page.TotalCount);
    }
}
