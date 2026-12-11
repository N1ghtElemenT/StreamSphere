namespace StreamSphere.Application.Features.Comments.Queries.GetVideoComments;

// Элемент списка комментариев: текст, автор, время — без лишних связей.
public sealed record CommentListItem(
    Guid Id,
    string AuthorName,
    string Text,
    DateTime CreatedAtUtc);
