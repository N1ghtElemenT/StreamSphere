namespace StreamSphere.Application.Features.Comments.Commands.AddComment;

// Результат добавления комментария: его ID (для создания ресурса 201).
public sealed record CommentAddedResult(Guid CommentId);
