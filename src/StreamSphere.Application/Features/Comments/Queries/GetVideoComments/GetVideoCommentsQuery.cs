namespace StreamSphere.Application.Features.Comments.Queries.GetVideoComments;

// Query ленты комментариев видео с пагинацией.
public sealed record GetVideoCommentsQuery(
    Guid VideoId,
    int Page = 1,
    int PageSize = 20);
