using Microsoft.AspNetCore.SignalR;
using StreamSphere.Application.Features.Chat.GetRecentMessages;
using StreamSphere.Application.Features.Chat.SendMessage;

namespace StreamSphere.Api.Hubs;

// ============================================================================
// SignalR Hub — ТРАНСПОРТНЫЙ слой чата. Вся «серверная» логика SignalR живёт
// в Api: подключения, группы, рассылка клиентам — это HTTP/WebSocket-транспорт.
//
//   Клиент --signalR--> ChatHub (Api) --Command/Query--> Handler (Application)
//                          |                                  |
//                          +--- ReceiveMessage/History <------+-- IChatMessageStore (Infrastructure)
//
// Hub НЕ содержит бизнес-логики: он разбирает аргументы, вызывает Handler
// и рассылает результат. Благодаря этому тот же SendMessageHandler можно
// переиспользовать из REST-эндпоинта или очереди без изменений.
//
// Регистрация: ServiceCollectionExtensions.AddSignalR() + app.MapHub<ChatHub>("/hubs/chat").
// SignalR входит в shared framework ASP.NET Core — отдельный NuGet не нужен.
// ============================================================================
public sealed class ChatHub : Hub
{
    // Имя группы = ID комнаты: рассылка идёт только участникам этой комнаты.
    private const string ReceiveMessageEvent = "ReceiveMessage";
    private const string ReceiveErrorEvent = "ReceiveError";
    private const string HistoryEvent = "History";

    private readonly SendMessageHandler _sendMessage;
    private readonly GetRecentMessagesHandler _getRecentMessages;

    public ChatHub(SendMessageHandler sendMessage, GetRecentMessagesHandler getRecentMessages)
    {
        _sendMessage = sendMessage;
        _getRecentMessages = getRecentMessages;
    }

    // Подключение: кладём соединение в группу комнаты и отдаём историю.
    // RoomId приходит из query string (?roomId=...): это параметр ТРАНСПОРТА,
    // он не попадает в тело команд — там только текст сообщения.
    public override async Task OnConnectedAsync()
    {
        var roomId = ParseRoomId(Context.GetHttpContext()?.Request.Query["roomId"]);

        if (roomId is not null)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(roomId.Value));

            // История — тоже сценарий Application (read-path), а не запрос к БД из хаба.
            var history = await _getRecentMessages.Handle(
                new GetRecentMessagesQuery(roomId.Value),
                Context.ConnectionAborted);

            if (history.IsSuccess)
            {
                await Clients.Caller.SendAsync(HistoryEvent, history.Value);
            }
        }

        await base.OnConnectedAsync();
    }

    // Отправка сообщения: Command -> Handler -> рассылка в группу.
    // Автор берётся из токена соединения (ICurrentUser), а не из аргументов —
    // клиент не может написать «от чужого имени».
    public async Task SendMessage(Guid roomId, string text)
    {
        var result = await _sendMessage.Handle(
            new SendMessageCommand(roomId, text),
            Context.ConnectionAborted);

        if (!result.IsSuccess)
        {
            // Ожидаемый отказ (401/400) уходит вызывающему, а не валяет соединение.
            await Clients.Caller.SendAsync(ReceiveErrorEvent, result.Error);
            return;
        }

        var message = result.Value!;

        // Рассылка — забота транспорта: Application ничего не знает о группах.
        await Clients.Group(GroupName(message.RoomId)).SendAsync(ReceiveMessageEvent, new
        {
            message.MessageId,
            message.RoomId,
            message.AuthorId,
            message.Text,
            message.CreatedAtUtc
        });
    }

    private static string GroupName(Guid roomId) => $"room:{roomId:D}";

    private static Guid? ParseRoomId(string? value) =>
        Guid.TryParse(value, out var roomId) ? roomId : null;
}
