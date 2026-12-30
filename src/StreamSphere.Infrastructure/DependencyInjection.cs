using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StreamSphere.Application.Abstractions.Ai;
using StreamSphere.Application.Abstractions.BackgroundJobs;
using StreamSphere.Application.Abstractions.Caching;
using StreamSphere.Application.Abstractions.Chat;
using StreamSphere.Application.Abstractions.Email;
using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Abstractions.Storage;
using StreamSphere.Infrastructure.Ai;
using StreamSphere.Infrastructure.BackgroundJobs;
using StreamSphere.Infrastructure.Caching;
using StreamSphere.Infrastructure.Chat;
using StreamSphere.Infrastructure.Email;
using StreamSphere.Infrastructure.Identity;
using StreamSphere.Infrastructure.Persistence;
using StreamSphere.Infrastructure.Persistence.Queries;
using StreamSphere.Infrastructure.Persistence.Repositories;
using StreamSphere.Infrastructure.Storage;

namespace StreamSphere.Infrastructure;

// Composition point Infrastructure: здесь регистрируются РЕАЛЬНЫЕ реализации
// портов, объявленных в Application (Dependency Inversion). Вызывается из
// Program.cs (Api) один раз: builder.Services.AddInfrastructure(configuration).
// Никакой бизнес-логики — только wiring и настройка внешних систем.
//
// Правило замены: любая строка ниже — переключатель технологии.
//   IVideoStorage  : LocalFileStorage  <-> S3FileStorage
//   ICacheService  : NullCacheService  <-> RedisCacheService
//   IEmailSender   : SmtpEmailSender   <-> SendGrid-адаптер
//   IAiTextModerator: StubAiTextModerator <-> OpenAI-адаптер
// Никакой Handler об этом не узнаёт.
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // --- Persistence (EF Core + PostgreSQL) ---
        // Одна сессия DbContext на HTTP-запрос (Scoped): все репозитории
        // одного запроса делят её и, значит, одну транзакцию при SaveChanges.
        // Строка подключения — из appsettings/переменных окружения
        // (ConnectionStrings__Main); секреты здесь не хранятся.
        var connectionString = configuration.GetConnectionString("Main")
            ?? throw new InvalidOperationException(
                "Connection string 'Main' is not configured. Set ConnectionStrings__Main or appsettings value.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        // AppDbContext реализует IUnitOfWork: одна точка фиксации изменений.
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

        // Репозитории (write-path) — реализации портов Application/Abstractions/Persistence.
        services.AddScoped<IVideoRepository, VideoRepository>();
        services.AddScoped<IChannelRepository, ChannelRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<IPlaylistRepository, PlaylistRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();

        // Read path: отдельный адаптер оптимизированных запросов каталога.
        services.AddScoped<IVideoReadQueries, VideoReadQueries>();

        // --- Storage: локальный диск как временная замена S3/MinIO ---
        // Прод: services.AddScoped<IVideoStorage, S3FileStorage>(); (см. S3FileStorage)
        services.AddScoped<IVideoStorage, LocalFileStorage>();

        // --- Identity: текущий пользователь из HttpContext и выпуск токенов ---
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<ITokenService, TokenService>();

        // --- Caching: заглушка; Redis подключается при реальной потребности ---
        // Прод (несколько инстансов): services.AddScoped<ICacheService, RedisCacheService>();
        services.AddScoped<ICacheService, NullCacheService>();

        // --- Email: порт нужен сценариям (подтверждение почты и т.п.) ---
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        // --- AI: умеренный порт; замена Stub -> реальный API не трогает Features ---
        services.AddScoped<IAiTextModerator, StubAiTextModerator>();

        // --- Background jobs: Application ставит задачи, host выполняет ---
        services.AddSingleton<IBackgroundJobQueue, InMemoryBackgroundJobQueue>();

        // --- Chat: in-memory для макета, в production -> таблица PostgreSQL ---
        services.AddSingleton<IChatMessageStore, InMemoryChatMessageStore>();

        return services;
    }
}
