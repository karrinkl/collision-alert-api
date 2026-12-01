namespace CollisionAlert.Application;

/// <summary>Запрошенный объект не найден.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string entity, object? key = null)
        : base($"Объект «{entity}» не найден.")
    {
    }
}

/// <summary>Ошибка проверки входных данных запроса.</summary>
public sealed class RequestValidationException : Exception
{
    public RequestValidationException(string message) : base(message)
    {
    }
}

/// <summary>Отказ во входе или доступе к операции.</summary>
public sealed class UnauthorizedAppException : Exception
{
    public UnauthorizedAppException(string message) : base(message)
    {
    }
}

/// <summary>Конфликт с уже существующими данными.</summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}

/// <summary>Конфликт параллельных изменений одного объекта.</summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException() : base(
        "Объект изменён другим пользователем. Обновите данные и повторите.")
    {
    }
}
