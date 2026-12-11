namespace StreamSphere.Application.Abstractions.Chat;

// ============================================================================
// ПОРТ хранения сообщений чата. Второй пример «интерфейс рядом с портом»:
// модель данных порта живёт в Abstractions/Chat, а не в Common и не в Api.
//
// Почему чат НЕ в Infrastructure: реальная реализация (PostgreSQL,
// Redis Streams, in-memory) — деталь; сценарий SendMessageHandler должен
// работать с любым хранилищем, подключённым в DI.
// ============================================================================
public sealed record ChatMessage(
    Guid Id,
    Guid RoomId,
    Guid AuthorId,
    string Text,
    DateTime CreatedAtUtc);

public interface IChatMessageStore
{
    Task AddAsync(ChatMessage message, CancellationToken cancellationToken = default);

    // История комнаты для загрузки при подключении (пагинация — как везде).
    Task<IReadOnlyList<ChatMessage>> GetRecentAsync(Guid roomId, int take, CancellationToken cancellationToken = default);
}
