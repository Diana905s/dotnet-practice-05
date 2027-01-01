using System.ComponentModel.DataAnnotations;

namespace Shop.Api.Dtos;

// Відповідь сервера
public record CategoryDto(int Id, string Name, string? Description);

// Запит клієнта (створення та зміна)
public record SaveCategoryDto(
    [Required, StringLength(100)] string Name,
    [StringLength(500)] string? Description);
