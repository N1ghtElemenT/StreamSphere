using StreamSphere.Application.Abstractions.Chat;
using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Chat.SendMessage;

// ============================================================================
// Сценарий отправки сообщения в чат: пример того, как SignalR-сценарии
// живут в Application, а транспорт (Hub) — в Api.
//
//   SignalR Hub (Api)  ->  SendMessageCommand  ->  этот Handler
//        ^                                          |
//        |             IChatMessageStore (порт)     |
//        +---- рассылка участникам комнаты          v
//                                          Infrastructure/Chat (хранилище)
//
// Handler НЕ знает про SignalR/Hub/группы: он сохраняет сообщение и
// возвращает результат. Кому и как рассылать — забота транспорта (Api).
// ============================================================================
public sealed class SendMessageHandler
{
    public const int MaxTextLength = 2000;

    private readonly IChatMessageStore _store;
    private readonly ICurrentUser _currentUser;

    public SendMessageHandler(IChatMessageStore store, ICurrentUser currentUser)
    {
        _store = store;
        _currentUser = currentUser;
    }

    public async Task<Result<SendMessageResult>> Handle(
        SendMessageCommand command,
        CancellationToken cancellationToken)
    {
        // Валидация входа. Здесь одна проверка длины — валидатор (отдельный
        // класс) создаётся, когда правил становится несколько и они нетривиальны
        // (см. UploadVideoValidator). Ошибка -> 400.
        if (string.IsNullOrWhiteSpace(command.Text))
        {
            return Result<SendMessageResult>.Failure("Message text is required.");
        }

        if (command.Text.Trim().Length > MaxTextLength)
        {
            return Result<SendMessageResult>.Failure(
                $"Message must be {MaxTextLength} characters or fewer.");
        }

        if (command.RoomId == Guid.Empty)
        {
            return Result<SendMessageResult>.Failure("Room is required.");
        }

        // Идентичность — из токена, не из payload SignalR-метода.
        var userId = _currentUser.UserId;
        if (userId is null)
        {
            return Result<SendMessageResult>.Unauthorized("Sign in to chat.");
        }

        var message = new ChatMessage(
            Id: Guid.NewGuid(),
            RoomId: command.RoomId,
            AuthorId: userId.Value,
            Text: command.Text.Trim(),
            CreatedAtUtc: DateTime.UtcNow);

        await _store.AddAsync(message, cancellationToken);

        return Result<SendMessageResult>.Success(new SendMessageResult(
            message.Id, message.RoomId, message.AuthorId, message.Text, message.CreatedAtUtc));
    }
}
