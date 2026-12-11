using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Exceptions;

namespace StreamSphere.Application.Features.Playlists.Commands.CreatePlaylist;

// Handler создания плейлиста: владелец из ICurrentUser, сохранение через порты.
public sealed class CreatePlaylistHandler
{
    private readonly IPlaylistRepository _playlists;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CreatePlaylistValidator _validator;

    public CreatePlaylistHandler(
        IPlaylistRepository playlists,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        CreatePlaylistValidator validator)
    {
        _playlists = playlists;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public Task<PlaylistCreatedResult> Handle(CreatePlaylistCommand command, CancellationToken cancellationToken)
    {
        // 1. Валидация -> ValidationException.
        var errors = _validator.Validate(command);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        // 2. Здесь будет сценарий:
        //    - ownerId = _currentUser.UserId ?? отказ (401);
        //    - создание Playlist (доменные правила в сущности);
        //    - _playlists.AddAsync + _unitOfWork.SaveChangesAsync.
        throw new NotImplementedException("Сценарий CreatePlaylist будет реализован при разработке.");
    }
}
