using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace StreamSphere.Api.Extensions;

// ============================================================================
// Настройки API-уровня: CORS, Rate Limiting, логирование HTTP, SignalR,
// контроллеры, аутентификация/авторизация. Вызывается из Program.cs.
// Здесь нет бизнес-логики — только HTTP-конфигурация (composition root Api).
//
// ОТЛИЧИЕ ОТ СОБСТВЕННЫХ КОМПОНЕНТОВ: всё, что ниже, — ВСТРОЕННЫЕ средства
// ASP.NET Core (shared framework, NuGet не требуется). Свои middleware
// (например CorrelationIdMiddleware) живут в Api/Middleware и регистрируются
// вручную в Program.cs через app.UseXxx(...).
// ============================================================================
public static class ServiceCollectionExtensions
{
    // Имя политики Rate Limiting; используется и в AddRateLimiter, и в UseRateLimiter.
    // Держим в ApiPolicyNames, чтобы не дублировать строку.
    public const string GlobalRateLimitPolicy = "global";

    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddControllers();

        // --- CORS ---
        // Разрешаем только конкретные origins фронтенда (из конфигурации).
        // AllowAnyOrigin не используется — это размывает границу безопасности.
        var frontendOrigins = configuration.GetSection("Cors:FrontendOrigins").Get<string[]>()
            ?? ["http://localhost:5173"];

        services.AddCors(options =>
        {
            options.AddPolicy(ApiPolicyNames.Frontend, policy => policy
                .WithOrigins(frontendOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod());
        });

        // --- HTTP request logging (встроенный) ---
        // Логирует метод, путь, статус, длительность каждого запроса.
        // Настраиваем, чтобы НЕ писать в лог тела/заголовки-секреты
        // (Authorization, Cookie) — типичная утечка данных при «простом» логгере.
        services.AddHttpLogging(options =>
        {
            options.LoggingFields = Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.RequestPath
                | Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.RequestMethod
                | Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.ResponseStatusCode
                | Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.Duration;

            options.CombineLogs = true;
        });

        // --- Rate limiting (встроенный) ---
        // Ограничение запросов — защита от перебора и DDoS-подобного флуда.
        // Ключ партиции — IP клиента: лимит на адрес, а не на всех подряд.
        // 429 Too Many Requests возвращается автоматически (RejectionStatusCode).
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Глобический лимит: применяется КО ВСЕМ запросам без доп. атрибутов.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            // Именованная политика — для ТОЧЕЧНЫХ лимитов на тяжёлых эндпоинтах.
            // Подключается атрибутом на методе контроллера:
            //   [EnableRateLimiting(GlobalRateLimitPolicy)]
            // Пример: загрузка видео — 5 файлов в минуту на пользователя.
            options.AddPolicy(GlobalRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });

        // --- SignalR (shared framework, пакет не нужен) ---
        // Hub-ы регистрируются здесь, карта эндпоинтов — в Program.cs (MapHub).
        services.AddSignalR();

        // --- Аутентификация ---
        // МАКЕТ: пакет Microsoft.AspNetCore.Authentication.JwtBearer не
        // устанавливается (условия задачи), поэтому схема не подключена.
        // После установки пакета здесь появится:
        //   services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        //       .AddJwtBearer(options =>
        //       {
        //           options.TokenValidationParameters = new TokenValidationParameters
        //           {
        //               ValidateIssuer = true,
        //               ValidateAudience = true,
        //               ValidateLifetime = true,
        //               ValidateIssuerSigningKey = true,
        //               ValidIssuer = configuration["Jwt:Issuer"],
        //               ValidAudience = configuration["Jwt:Audience"],
        //               IssuerSigningKey = new SymmetricSecurityKey(
        //                   Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!))
        //           };
        //       });
        // Ключ подписи (Jwt:Key) — СЕКРЕТ: user secrets / env / secret store,
        // НИКОГДА не коммитится в Git и не хранится в appsettings.json репозитория.
        //
        // До подключения схемы ICurrentUser.UserId всегда null -> сценарии
        // честно отвечают 401 (Result.Unauthorized).

        // --- Авторизация ---
        // Политики = именованные требования поверх схем аутентификации.
        // Ролевая авторизация (пример для реализации):
        //   options.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
        //   options.AddPolicy("ModeratorOnly", p => p.RequireRole("Admin", "Moderator"));
        // и применение на контроллере: [Authorize(Policy = "AdminOnly")].
        // РЕСУРСНАЯ авторизация («свой ли это ресурс?») в политику не кладут —
        // она живёт в Handler'е через ICurrentUser (см. PublishVideoHandler).
        services.AddAuthorization();

        return services;
    }
}
