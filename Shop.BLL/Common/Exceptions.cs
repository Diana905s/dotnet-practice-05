namespace Shop.BLL.Common;

// 404 - запис не знайдено
public class NotFoundException(string message) : Exception(message);

// 409 - конфлікт зі станом даних
public class ConflictException(string message) : Exception(message);

// 403 - немає прав на цей запис
public class ForbiddenException(string message) : Exception(message);

// 422 - порушено бізнес-правило
public class BusinessRuleException(string message) : Exception(message);

// 400 - помилка в конкретному полі запиту
public class RequestValidationException(string field, string message) : Exception(message)
{
    public string Field { get; } = field;
}
