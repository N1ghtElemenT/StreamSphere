using StreamSphere.Application.Abstractions.Chat;

namespace StreamSphere.Infrastructure.Chat;

// ============================================================================
// In-memory хранилище сообщений чата — рабочая реализация порта
// IChatMessageStore для разработки и демонстрации.
//
// В production заменяется на PostgreSQL (обычная таблица chat_messages)
// или Redis Streams — тот же порт, та же DI-строка. Сценарий
// SendMessageHandler об этом не узнаёт.
//
// Ограничение реализации: история живёт только в памяти процесса и
// теряется при перезапуске — для демонстрации архитектуры допустимо,
// для продакшена нет (см. docs/optional-integrations.md).
// ============================================================================
internal sealed class InMemoryChatMessageStore : IChatMessageStore
{
    private readonly object _sync = new();
    private readonly Dictionary<Guid, List<ChatMessage>> _messagesByRoom = new();

    public Task AddAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            if (!_messagesByRoom.TryGetValue(message.RoomId, out var list))
            {
                list = new List<ChatMessage>();
                _messagesByRoom[message.RoomId] = list;
            }

            list.Add(message);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ChatMessage>> GetRecentAsync(Guid roomId, int take, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            if (!_messagesByRoom.TryGetValue(roomId, out var list))
            {
                return Task.FromResult<IReadOnlyList<ChatMessage>>(Array.Empty<ChatMessage>());
            }

            // Последние N сообщений в хронологическом порядке —
            // тот же приём, что в SQL через ORDER BY ... DESC LIMIT n.
            var recent = list
                .Skip(Math.Max(0, list.Count - Math.Max(1, take)))
                .ToArray();

            return Task.FromResult<IReadOnlyList<ChatMessage>>(recent);
        }
    }
}
