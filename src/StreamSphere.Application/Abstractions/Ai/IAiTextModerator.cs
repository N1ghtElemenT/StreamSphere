namespace StreamSphere.Application.Abstractions.Ai;

// ============================================================================
// ПОРТ AI-провайдера: умеренная абстракция над внешним AI API.
//
// Где что лежит (см. docs/optional-integrations.md):
//   * AI-сценарий (use case)       -> Application/Features/...
//   * Интерфейс провайдера (порт)  -> Application/Abstractions/Ai (этот файл)
//   * Работа с конкретным API      -> Infrastructure/Ai (HTTP-клиент, ключи)
//
// Порт описывает НАДОБНОСТЬ («проверь текст на запрещённое»), а не
// конкретику («позвони в OpenAI с model=gpt-...»): иначе Application
// начнёт зависеть от провайдера, и его смена снова станет правкой сценариев.
// ============================================================================
public interface IAiTextModerator
{
    // Результат отдельной моделью рядом с портом: порт имеет право
    // определять собственные типы данных (он и есть граница).
    Task<AiModerationResult> ModerateTextAsync(string text, CancellationToken cancellationToken = default);
}

// Вердикт модерации. IsAllowed=false -> сценарий отклонит материал
// с понятной причиной (Reason), не превращая отказ AI в 500.
public sealed record AiModerationResult(bool IsAllowed, string? Reason);
