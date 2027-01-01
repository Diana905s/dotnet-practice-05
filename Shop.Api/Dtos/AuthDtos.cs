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
