using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Exceptions;

namespace StreamSphere.Application.Features.Comments.Commands.AddComment;

// Handler добавления комментария: проверяет существование видео,
// права комментирования, берёт автора из ICurrentUser. Тело — макет.
public sealed class AddCommentHandler
{
    private readonly ICommentRepository _comments;
    private readonly IVideoRepository _videos;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly AddCommentValidator _validator;

    public AddCommentHandler(
        ICommentRepository comments,
        IVideoRepository videos,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        AddCommentValidator validator)
    {
        _comments = comments;
        _videos = videos;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public Task<CommentAddedResult> Handle(AddCommentCommand command, CancellationToken cancellationToken)
    {
        // 1. Валидация -> ValidationException.
        var errors = _validator.Validate(command);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        // 2. Здесь будет сценарий:
        //    - userId = _currentUser.UserId ?? отказ (401);
        //    - video = await _videos.GetByIdAsync(command.VideoId) — иначе 404;
        //    - проверить, что видео можно комментировать (статус/видимость);
        //    - создать Comment (VideoId, AuthorId = userId, Text);
        //    - _comments.AddAsync + _unitOfWork.SaveChangesAsync.
        throw new NotImplementedException("Сценарий AddComment будет реализован при разработке.");
    }
}
