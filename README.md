# Практичні роботи №5-8: ASP.NET Core Web API

Варіант 1: інтернет-магазин (каталог, замовлення, JWT, шари API / BLL / DAL, тести).

## Запуск

Потрібен .NET 10 SDK. Найпростіше у Windows: двічі клацнути `RUN.bat`.

Вручну: один раз задайте ключ підпису (від 32 символів):

    dotnet user-secrets set "Jwt:Key" "будь-який-довгий-випадковий-рядок" --project Shop.Api
    dotnet run --project Shop.Api

Scalar: http://localhost:5024/scalar

## Тести

    dotnet test Shop.slnx

або двічі клацнути `TEST.bat`.
