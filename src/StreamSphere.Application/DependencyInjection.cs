using Microsoft.Extensions.DependencyInjection;
using StreamSphere.Application.Features.Chat.GetRecentMessages;
using StreamSphere.Application.Features.Chat.SendMessage;
using StreamSphere.Application.Features.Channels.Commands.CreateChannel;
using StreamSphere.Application.Features.Channels.Queries.GetChannelById;
using StreamSphere.Application.Features.Comments.Commands.AddComment;
using StreamSphere.Application.Features.Comments.Queries.GetVideoComments;
using StreamSphere.Application.Features.Playlists.Commands.AddVideoToPlaylist;
using StreamSphere.Application.Features.Playlists.Commands.CreatePlaylist;
using StreamSphere.Application.Features.Playlists.Queries.GetPlaylistById;
using StreamSphere.Application.Features.Subscriptions.Commands.SubscribeToChannel;
using StreamSphere.Application.Features.Subscriptions.Commands.UnsubscribeFromChannel;
using StreamSphere.Application.Features.Subscriptions.Queries.GetSubscriptionStatus;
using StreamSphere.Application.Features.Users.Commands.RegisterUser;
using StreamSphere.Application.Features.Users.Queries.GetUserById;
using StreamSphere.Application.Features.Videos.Commands.PublishVideo;
using StreamSphere.Application.Features.Videos.Commands.UploadVideo;
using StreamSphere.Application.Features.Videos.Queries.GetVideoById;
using StreamSphere.Application.Features.Videos.Queries.SearchVideos;

namespace StreamSphere.Application;

// Composition point слоя Application: сюда добавляется DI-регистрация
// новых Handler'ов и Validator'ов. Вызывается из Program.cs (Api) через
// builder.Services.AddApplication(). Handlers регистрируются как scoped-классы
// и вызываются контроллерами напрямую — без MediatR и собственных шин команд.
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // --- Videos ---
        // Show-case сценарии реализованы полностью (см. docs/request-lifecycle.md):
        // UploadVideo, PublishVideo, GetVideoById. Остальные Handler'ы —
        // осмысленные заглушки с пошаговым планом в комментариях.
        services.AddScoped<UploadVideoHandler>();
        services.AddScoped<UploadVideoValidator>();
        services.AddScoped<PublishVideoHandler>();
        services.AddScoped<GetVideoByIdHandler>();
        services.AddScoped<SearchVideosHandler>();

        // --- Users ---
        services.AddScoped<RegisterUserHandler>();
        services.AddScoped<RegisterUserValidator>();
        services.AddScoped<GetUserByIdHandler>();

        // --- Channels ---
        services.AddScoped<CreateChannelHandler>();
        services.AddScoped<CreateChannelValidator>();
        services.AddScoped<GetChannelByIdHandler>();

        // --- Comments ---
        services.AddScoped<AddCommentHandler>();
        services.AddScoped<AddCommentValidator>();
        services.AddScoped<GetVideoCommentsHandler>();

        // --- Playlists ---
        services.AddScoped<CreatePlaylistHandler>();
        services.AddScoped<CreatePlaylistValidator>();
        services.AddScoped<AddVideoToPlaylistHandler>();
        services.AddScoped<GetPlaylistByIdHandler>();

        // --- Subscriptions ---
        services.AddScoped<SubscribeToChannelHandler>();
        services.AddScoped<UnsubscribeFromChannelHandler>();
        services.AddScoped<GetSubscriptionStatusHandler>();

        // --- Chat (SignalR-сценарий, транспорт живёт в Api/Hubs) ---
        services.AddScoped<SendMessageHandler>();
        services.AddScoped<GetRecentMessagesHandler>();

        return services;
    }
}
