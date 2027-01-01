using System.ComponentModel.DataAnnotations;

namespace Shop.BLL.Users;

public record UserDto(int Id, string Email, string Role, bool IsActive);

public record ChangeRoleDto(
    [Required, RegularExpression("^(Admin|Staff|Customer)$",
        ErrorMessage = "Роль: Admin, Staff або Customer.")] string Role);
