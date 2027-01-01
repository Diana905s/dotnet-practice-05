using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Auth;
using Shop.Api.Dtos;
using Shop.Api.Errors;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(
    AppDbContext db, TokenService tokens, IPasswordHasher<User> hasher) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<TokenDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TokenDto>> Register(RegisterDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email.ToLower() == email))
            throw new ConflictException("Користувач з таким email вже є.");

        // Роль завжди Customer: клієнт не може обрати її сам
        var role = await db.Roles.SingleAsync(r => r.Name == RoleNames.Customer);
        var user = new User
        {
            Email = email, Role = role, IsActive = true, CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = hasher.HashPassword(user, dto.Password);

        // Профіль і користувач зберігаються одним SaveChangesAsync
        db.Customers.Add(new Customer
        {
            User = user,
            FullName = dto.FullName,
            Phone = dto.Phone,
            DeliveryAddress = dto.DeliveryAddress
        });
        await db.SaveChangesAsync();

        var (token, expires) = tokens.Create(user, role.Name);
        return Created("/api/me", new TokenDto(token, expires));
    }

    [HttpPost("login")]
    [ProducesResponseType<TokenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenDto>> Login(LoginDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();
        var user = await db.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

        // Однакова відповідь для невідомого email і неправильного пароля
        if (user == null || !user.IsActive ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password)
                == PasswordVerificationResult.Failed)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized,
                detail: "Неправильний email або пароль.");
        }

        var (token, expires) = tokens.Create(user, user.Role.Name);
        return new TokenDto(token, expires);
    }
}
