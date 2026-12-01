using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace CollisionAlert.Api.Middleware;

/// <summary>ФТ-18: единый формат ошибок и соответствие исключений кодам
/// HTTP. Неожиданные исключения скрывают детали.</summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) =>
        _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext context,
        Exception exception, CancellationToken ct)
    {
        var status = exception switch
        {
            Application.NotFoundException => StatusCodes.Status404NotFound,
            Application.RequestValidationException =>
                StatusCodes.Status400BadRequest,
            Domain.DomainValidationException => StatusCodes.Status400BadRequest,
            Application.UnauthorizedAppException =>
                StatusCodes.Status401Unauthorized,
            Domain.AlarmOwnershipException => StatusCodes.Status403Forbidden,
            Application.ConflictException or
                Application.ConcurrencyConflictException or
                Domain.InvalidAlarmTransitionException or
                Domain.IncidentStateException =>
                StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };
        if (status >= StatusCodes.Status500InternalServerError)
            _logger.LogError(exception,
                "Необработанное исключение при обработке запроса");
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        var body = new Dictionary<string, object?>
        {
            ["status"] = status,
            ["title"] = status == StatusCodes.Status500InternalServerError
                ? "Внутренняя ошибка сервера"
                : ReasonPhrases.GetReasonPhrase(status),
            ["instance"] = context.Request.Path.Value
        };
        if (status < StatusCodes.Status500InternalServerError)
            body["detail"] = exception.Message;
        await context.Response.WriteAsync(JsonSerializer.Serialize(body), ct);
        return true;
    }
}
