using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Pagination;
using StreamSphere.Domain.Comments;

namespace StreamSphere.Infrastructure.Persistence.Repositories;

// Реализация порта ICommentRepository (EF Core). МАКЕТ: заглушки методов.
internal sealed class CommentRepository : ICommentRepository
{
    public Task<PagedResult<Comment>> GetByVideoIdAsync(
        Guid videoId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }

    public Task AddAsync(Comment comment, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Заработает после подключения EF Core.");
    }
}
