namespace Shop.Api.Auth;

// Налаштування токена (розділ "Jwt"). Key зберігається в User Secrets
public class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int LifetimeMinutes { get; set; } = 60;
}
