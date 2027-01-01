using System.ComponentModel.DataAnnotations;

namespace Shop.Api.Dtos;

public record RegisterDto(
    [Required, EmailAddress, StringLength(100)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password,
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required, StringLength(20, MinimumLength = 5)] string Phone,
    [Required, StringLength(200, MinimumLength = 5)] string DeliveryAddress);

public record LoginDto([Required] string Email, [Required] string Password);

public record TokenDto(string Token, DateTime ExpiresAt);

public record CustomerDto(int Id, string FullName, string Phone, string DeliveryAddress);

public record MeDto(int Id, string Email, string Role, CustomerDto? Customer);

public record UserDto(int Id, string Email, string Role, bool IsActive);

public record ChangeRoleDto(
    [Required, RegularExpression("^(Admin|Staff|Customer)$",
        ErrorMessage = "Роль: Admin, Staff або Customer.")] string Role);

public class PageQuery
{
    [Range(1, 1_000_000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 10;
}
