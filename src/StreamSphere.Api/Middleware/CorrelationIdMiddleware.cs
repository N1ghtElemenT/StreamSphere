using System.Diagnostics;

namespace StreamSphere.Api.Middleware;

// ============================================================================
// СОБСТВЕННЫЙ middleware: Correlation ID (идентификатор корреляции запроса).
//
// Зачем: один HTTP-запрос проходит middleware -> контроллер -> Handler ->
// несколько вызовов БД/хранилищ. Чтобы найти ВСЕ логи одного запроса, ему
// присваивается сквозной ID, который:
//   * возвращается в ответе заголовком X-Correlation-ID;
//   * подставляется в TraceIdentifier, поэтому попадает в логи и ProblemDetails.traceId.
//
// КАК ОТЛИЧИТЬ СВОЙ MIDDLEWARE ОТ ВСТРОЕННОГО:
//   свой    — этот класс (пользовательская логика, регистрируется app.UseXxx());
//   встроенные — UseExceptionHandler, UseCors, UseAuthentication,
//               UseAuthorization, UseHttpLogging, UseRateLimiter (ASP.NET Core).
// Свои пишутся только тогда, когда штатного механизма нет (или он не подходит).
//
// Порядок: регистрируется РАНЬШЕ логирования и контроллеров, чтобы ID был
// доступен всем последующим компонентам (см. Program.cs).
// ============================================================================
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Приёмник ID: доверяем присланному значению только в разумных пределах
        // (длина/символы), иначе клиент может подставить мусор в логи.
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var values)
            ? Sanitize(values.ToString())
            : null;

        if (string.IsNullOrEmpty(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N");
        }

        // TraceIdentifier — то, что уже используют встроенные логи ASP.NET Core;
        // выравниваем свои и системные записи по одному идентификатору.
        context.TraceIdentifier = correlationId;
        context.Items[HeaderName] = correlationId;

        // Возвращаем ID клиенту: по нему можно потом пожаловаться на запрос,
        // а разработчик найдёт нужные строки в логах/трейсе.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        // Область логирования: все записи внутри запроса получают CorrelationId
        // без ручного пробрасывания в каждый Logger.Log.
        using (_logger.BeginScope(new Dictionary<string, object?> { ["CorrelationId"] = correlationId }))
        {
            try
            {
                await _next(context);
            }
            catch (Exception exception)
            {
                // Привязываем исключение к запросу ДО того, как его поймает
                // GlobalExceptionHandler: в 500-м ответе уже будет traceId.
                _logger.LogError(
                    exception,
                    "Request {Method} {Path} failed with correlation {CorrelationId}",
                    context.Request.Method,
                    context.Request.Path,
                    correlationId);
                throw;
            }
        }
    }

    private static string Sanitize(string value)
    {
        // Разрешаем только «читаемый» ID: буквы/цифры/дефис, максимум 64 символа.
        var trimmed = value.Length > 64 ? value[..64] : value;
        return new string(trimmed.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_').ToArray());
    }
}
