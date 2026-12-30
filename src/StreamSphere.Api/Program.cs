using StreamSphere.Api.ExceptionHandlers;
using StreamSphere.Api.Extensions;
using StreamSphere.Api.Hubs;
using StreamSphere.Api.Middleware;
using StreamSphere.Application;
using StreamSphere.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// COMPOSITION ROOT: единственное место, где знание о конкретных реализациях
// сходится воедино. Слева — регистрации слоёв, справа — настройки HTTP.
// Никакой бизнес-логики здесь нет.
//
// Порядок регистраций важен для читаемости, но не для корректности:
//   1) AddApplication()         — Handler'ы/Validator'ы сценариев;
//   2) AddInfrastructure(...)   — реализации портов (БД, хранилище, кэш...);
//   3) AddApiServices(...)      — CORS, rate limiting, логирование, SignalR, auth;
//   4) AddExceptionHandler      — глобальный перехват исключений.
// Знание о реализациях сосредоточено здесь и в двух DI-файлах слоёв.
// ============================================================================
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApiServices(builder.Configuration);

// Глобальная обработка исключений -> единый ProblemDetails (см. GlobalExceptionHandler).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Health checks: базовый эндпоинт /health (200 Healthy / 500 Unhealthy).
// Проверка БД не вешается намеренно: /health отражает состояние ПРОЦЕССА API,
// доступность PostgreSQL смотрят средствами compose (healthcheck pg_isready).
builder.Services.AddHealthChecks();

var app = builder.Build();

// ============================================================================
// HTTP PIPELINE — порядок middleware ОСОЗНАННЫЙ (читается сверху вниз):
//
//  1. UseExceptionHandler — ПЕРВЫМ: ловит ошибки всех последующих компонентов,
//     включая ошибки самих middleware. Если поставить его после — часть
//     исключений уйдёт в штатный 500 без ProblemDetails.
//  2. UseCorrelationId — свой middleware: сквозной ID запроса должен быть
//     установлен ДО логирования, чтобы попасть во все записи.
//  3. UseHttpLogging — встроенный: фиксирует запрос/ответ. После корреляции,
//     до обработки — чтобы логировать и успешные, и упавшие запросы.
//  4. UseCors — до аутентификации: preflight-запросы OPTIONS должны
//     проходить без токена, иначе браузер не сможет сделать POST/PUT.
//  5. UseAuthentication — вычисляет HttpContext.User из токена (claims).
//     Нужен ДО авторизации: она принимает решения на основе идентичности.
//  6. UseAuthorization — применяет [Authorize]/политики к эндпоинтам.
//  7. UseRateLimiter — после аутентификации: лимит можно вешать и на
//     пользователя (partition по имени), и на IP; до контроллеров.
//  8. MapControllers / MapHub — эндпоинты, конец пайплайна.
//
// Свои middleware (CorrelationId) и встроенные (остальные) различаются по
// способу регистрации: свои — app.UseMiddleware<T>(), встроенные — app.UseXxx().
// ============================================================================
app.UseExceptionHandler();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseHttpLogging();
app.UseCors(ApiPolicyNames.Frontend);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

// Health check endpoint: используется compose/оркестраторами и разработчиком
// для быстрой проверки, что процесс API жив и принимает запросы.
app.MapHealthChecks("/health");

// SignalR: Hub — транспортный слой чата, логика — в Application
// (см. Api/Hubs/ChatHub.cs и Features/Chat).
app.MapHub<ChatHub>("/hubs/chat");

app.Run();

// Partial-класс нужен для интеграционных тестов (WebApplicationFactory).
public partial class Program;
