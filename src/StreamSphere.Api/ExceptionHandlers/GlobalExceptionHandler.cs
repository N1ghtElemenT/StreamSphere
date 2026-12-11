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
// ГДЕ НАХОДЯТСЯ ОСТАЛЬНЫЕ СТАТУСЫ:
//   400 -> ValidationException (здесь) / Result.Failure (ResultExtensions)
//   401 -> Result.Unauthorized (ResultExtensions) либо аутентификация
//          (UseAuthentication с [Authorize], когда JWT-схема подключена)
//   403 -> Result.Forbidden / авторизация   (ResultExtensions / UseAuthorization)
//   404 -> Result.NotFound                   (ResultExtensions)
//   409 -> DomainRuleException (здесь) / Result.Conflict (ResultExtensions)
//   429 -> UseRateLimiter (встроенный)
//   500 -> всё прочее (здесь) — стек-трейс не раскрывается наружу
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

        // Статус по типу исключения:
        // валидация -> 400, нарушение доменного правила -> 409,
        // неожиданная ошибка -> 500 без раскрытия деталей наружу.
        var (statusCode, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Validation failed"),
            DomainRuleException => (StatusCodes.Status409Conflict, "Domain rule violated"),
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
