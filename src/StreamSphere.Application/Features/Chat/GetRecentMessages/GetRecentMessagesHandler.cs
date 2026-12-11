using StreamSphere.Application.Abstractions.Chat;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Chat.GetRecentMessages;

// ============================================================================
// Read-path чата: Handler читает через порт IChatMessageStore и вручную
// проецирует модель порта в Response (маппинг без библиотек — пара строк).
// Ровно та же схема, что у GetVideoById: Query -> Handler -> порт ->
// Infrastructure -> Response -> HTTP.
// ============================================================================
public sealed class GetRecentMessagesHandler
{
    public const int MaxTake = 200;

    private readonly IChatMessageStore _store;

    public GetRecentMessagesHandler(IChatMessageStore store)
    {
        _store = store;
    }

    public async Task<Result<IReadOnlyList<ChatMessageResponse>>> Handle(
        GetRecentMessagesQuery query,
        CancellationToken cancellationToken)
    {
        if (query.RoomId == Guid.Empty)
        {
            return Result<IReadOnlyList<ChatMessageResponse>>.Failure("Room is required.");
        }

        // Лимит берётся из константы сценария, а не из query string как есть:
        // клиент не должен диктовать, сколько данных отгружать.
        var take = Math.Clamp(query.Take, 1, MaxTake);

        var messages = await _store.GetRecentAsync(query.RoomId, take, cancellationToken);

        var response = messages
            .Select(m => new ChatMessageResponse(m.Id, m.RoomId, m.AuthorId, m.Text, m.CreatedAtUtc))
            .ToArray();

        return Result<IReadOnlyList<ChatMessageResponse>>.Success(response);
    }
}
