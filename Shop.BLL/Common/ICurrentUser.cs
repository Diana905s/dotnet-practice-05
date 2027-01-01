using Shop.DAL.Entities;

namespace Shop.BLL.Common;

// Хто зараз виконує запит. BLL не знає нічого про HTTP
public interface ICurrentUser
{
    int UserId { get; }
    string Role { get; }
}

public static class CurrentUserExtensions
{
    public static bool IsStaff(this ICurrentUser user) =>
        user.Role == RoleNames.Staff || user.Role == RoleNames.Admin;
}
