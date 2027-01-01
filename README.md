# Практичні роботи №5-7: ASP.NET Core Web API

Варіант 1: інтернет-магазин (каталог, замовлення, JWT-автентифікація).

## Запуск

Потрібен .NET 10 SDK. Один раз задайте ключ підпису (від 32 символів):

    dotnet user-secrets set "Jwt:Key" "будь-який-довгий-випадковий-рядок" --project Shop.Api
    dotnet run --project Shop.Api

Scalar: http://localhost:5024/scalar
