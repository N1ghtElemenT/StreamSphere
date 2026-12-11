using StreamSphere.Application.Common.Pagination;
using StreamSphere.Domain.Comments;

namespace StreamSphere.Application.Abstractions.Persistence;

// Порт репозитория комментариев: чтение ленты комментариев видео
// и добавление нового. Пагинация на уровне контракта — UI не грузит всё сразу.
public interface ICommentRepository
{
    Task<PagedResult<Comment>> GetByVideoIdAsync(
        Guid videoId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task AddAsync(Comment comment, CancellationToken cancellationToken = default);
}
