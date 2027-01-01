namespace Shop.BLL.Customers;

public record CustomerDto(int Id, string FullName, string Phone, string DeliveryAddress);

public record MeDto(int Id, string Email, string Role, CustomerDto? Customer);
