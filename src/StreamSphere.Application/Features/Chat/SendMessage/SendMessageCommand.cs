namespace StreamSphere.Application.Features.Chat.SendMessage;

// Команда отправки сообщения в комнату чата. RoomId — часть данных сценария:
// из какого места (комнаты) пришло сообщение. Автор НЕ приходит из тела —
// только из ICurrentUser, чтобы нельзя было написать «от чужого имени».
public sealed record SendMessageCommand(Guid RoomId, string Text);
