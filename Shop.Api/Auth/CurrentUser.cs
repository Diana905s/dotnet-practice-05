using System.Security.Claims;
using Shop.BLL.Common;

namespace Shop.Api.Auth;

// Реалізація ICurrentUser: читає дані з токена поточного HTTP-запиту
public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal User => accessor.HttpContext!.User;

    public int UserId => User.GetUserId();
    public string Role => User.FindFirstValue("role")!;
}
