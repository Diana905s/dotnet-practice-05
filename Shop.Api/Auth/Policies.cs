using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Shop.DAL.Entities;

namespace Shop.Api.Auth;

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string StaffOnly = "StaffOnly";
}

public static class UserExtensions
{
    // Id користувача беремо тільки з токена
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    public static bool IsStaff(this ClaimsPrincipal user) =>
        user.IsInRole(RoleNames.Staff) || user.IsInRole(RoleNames.Admin);
}
