using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using StreamSphere.Application.Common.Exceptions;
using StreamSphere.Domain.Shared.DomainExceptions;

namespace StreamSphere.Api.ExceptionHandlers;

// Централизованная обработка исключений -> единый формат ProblemDetails.
// Ловит ошибки ВСЕХ слоёв в одном месте: контроллеры и Handler'ы не пишут
// try/catch ради HTTP-статусов. Знание об исключениях Domain/Application
// здесь допустимо: Api — внешний слой, ему можно знать о внутренних типах.
//
// СООТВЕТСТВИЕ СТАТУСОВ (одна таблица на весь проект):
//   ValidationException     -> 400  (невалидные входные данные + список errors)
//   ForbiddenException      -> 403  (вход есть, прав нет)
//   NotFoundException       -> 404  (ресурса нет)
//   DomainRuleException     -> 409  (нарушено бизнес-правило Domain)
//   ConflictException       -> 409  (конфликт состояния на уровне сценария)
//   прочее                 -> 500  (traceId, БЕЗ стек-трейса наружу)
// Остальные статусы назначают НЕ исключения:
//   401 -> Result.Unauthorized (ResultExtensions) либо аутентификация;
//   404/403/409 по Result     -> ResultExtensions;
//   429 -> UseRateLimiter (встроенный).
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Клиент закрыл соединение — это не ошибка сервера: не пишем 500
        // и не засоряем логи стек-трейсами отменённых запросов.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            return true;
        }

        // Статус по типу исключения (см. таблицу в шапке файла).
        var (statusCode, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Validation failed"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Access denied"),
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            DomainRuleException => (StatusCodes.Status409Conflict, "Domain rule violated"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            // Логируем подробности на сервере; стек-трейс клиенту не отдаём.
            _logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(exception, "Request rejected with {StatusCode} for {Method} {Path}",
                statusCode, httpContext.Request.Method, httpContext.Request.Path);
        }

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Instance = httpContext.Request.Path
        };

        // Сообщения исключений Domain/Application написаны для пользователей
        // сценария и не содержат деталей реализации — их можно отдавать.
        // Стек-трейс НИКОГДА не попадает в ответ (ни здесь, ни в Detail).
        if (statusCode != StatusCodes.Status500InternalServerError)
        {
            problem.Detail = exception.Message;
        }

        if (exception is ValidationException validationException)
        {
            problem.Extensions["errors"] = validationException.Errors;
        }

        problem.Extensions["traceId"] = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }
}
