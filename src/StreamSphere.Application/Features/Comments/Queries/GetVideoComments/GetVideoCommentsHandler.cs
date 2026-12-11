using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Pagination;

namespace StreamSphere.Application.Features.Comments.Queries.GetVideoComments;

// Хендлер ленты комментариев: чтение через ICommentRepository + пагинация.
public sealed class GetVideoCommentsHandler
{
    private readonly ICommentRepository _comments;

    public GetVideoCommentsHandler(ICommentRepository comments)
    {
        _comments = comments;
    }

    public Task<PagedResult<CommentListItem>> Handle(
        GetVideoCommentsQuery query,
        CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - page = await _comments.GetByVideoIdAsync(query.VideoId, query.Page, query.PageSize, ct);
        //    - проекция Comment -> CommentListItem (имя автора — join/projection).
        throw new NotImplementedException("Сценарий GetVideoComments будет реализован при разработке.");
    }
}
