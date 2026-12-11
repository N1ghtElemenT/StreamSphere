namespace StreamSphere.Application.Features.Comments.Commands.AddComment;

// Команда добавления комментария к видео. VideoId может приходить из route,
// а AuthorId берётся из ICurrentUser — клиент не передаёт автора.
public sealed record AddCommentCommand(
    Guid VideoId,
    string Text);
