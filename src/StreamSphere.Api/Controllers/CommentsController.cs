using Microsoft.AspNetCore.Mvc;
using StreamSphere.Api.Contracts.Comments;
using StreamSphere.Api.Extensions;
using StreamSphere.Application.Common.Pagination;
using StreamSphere.Application.Features.Comments.Commands.AddComment;
using StreamSphere.Application.Features.Comments.Queries.GetVideoComments;

namespace StreamSphere.Api.Controllers;

// Комментарии принадлежат видео, поэтому ресурсный путь — /api/videos/{videoId}/comments.
[ApiController]
[Route("api/videos/{videoId:guid}/comments")]
public sealed class CommentsController : ControllerBase
{
    private readonly AddCommentHandler _addComment;
    private readonly GetVideoCommentsHandler _getVideoComments;

    public CommentsController(
        AddCommentHandler addComment,
        GetVideoCommentsHandler getVideoComments)
    {
        _addComment = addComment;
        _getVideoComments = getVideoComments;
    }

    // GET /api/videos/{videoId}/comments — лента комментариев с пагинацией.
    [HttpGet]
    public async Task<ActionResult<PagedResult<CommentListItem>>> GetByVideo(
        Guid videoId,
        [FromQuery] GetVideoCommentsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await _getVideoComments.Handle(
            query with { VideoId = videoId },
            cancellationToken);

        return Ok(result);
    }

    // POST /api/videos/{videoId}/comments — добавление комментария.
    // VideoId приходит из route, а не из тела: текст в отдельном контракте.
    [HttpPost]
    public async Task<ActionResult<CommentAddedResult>> Add(
        Guid videoId,
        [FromBody] AddCommentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _addComment.Handle(
            new AddCommentCommand(videoId, request.Text),
            cancellationToken);

        return CreatedAtAction(nameof(GetByVideo), new { videoId }, result);
    }
}
