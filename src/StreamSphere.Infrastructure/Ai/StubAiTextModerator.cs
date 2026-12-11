using Microsoft.Extensions.Logging;
using StreamSphere.Application.Abstractions.Ai;

namespace StreamSphere.Infrastructure.Ai;

// ============================================================================
// Заглушка AI-провайдера: всегда «пропускает» текст.
//
// Зачем Null-объект, а не NotImplementedException: сценарий модерации должен
// работать, даже если AI ещё не подключён, — иначе весь пайплайн падает.
// Замена на реальный адаптер (OpenAI/Anthropic/локальная модель) снова
// происходит заменой класса в DependencyInjection.cs.
//
// МАКЕТ: реального вызова API нет. При реализации — только здесь:
//   - HTTP-клиент к конкретному API (HttpClient + ключ из конфигурации);
//   - ретраи, таймауты, кэширование ответов (ICacheService);
//   - ключ — из переменных окружения/secret store, никогда в Git.
// Application увидит только порт IAiTextModerator и вердикт AiModerationResult.
// ============================================================================
internal sealed class StubAiTextModerator : IAiTextModerator
{
    private readonly ILogger<StubAiTextModerator> _logger;

    public StubAiTextModerator(ILogger<StubAiTextModerator> logger)
    {
        _logger = logger;
    }

    public Task<AiModerationResult> ModerateTextAsync(string text, CancellationToken cancellationToken = default)
    {
        // Заглушка: без подключённого провайдера пропускаем всё.
        // При реализации здесь — запрос к AI API + нормализация вердикта
        // в AiModerationResult(IsAllowed, Reason).
        _logger.LogDebug("Moderation skipped ({Length} chars): AI provider not configured.", text.Length);
        return Task.FromResult(new AiModerationResult(IsAllowed: true, Reason: null));
    }
}
