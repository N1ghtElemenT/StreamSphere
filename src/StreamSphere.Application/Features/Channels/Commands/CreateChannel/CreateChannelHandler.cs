using StreamSphere.Application.Abstractions.Identity;
using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Exceptions;

namespace StreamSphere.Application.Features.Channels.Commands.CreateChannel;

// Handler создания канала: владелец определяется по ICurrentUser,
// а не по данным из запроса. Тело сценария — макет.
public sealed class CreateChannelHandler
{
    private readonly IChannelRepository _channels;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CreateChannelValidator _validator;

    public CreateChannelHandler(
        IChannelRepository channels,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        CreateChannelValidator validator)
    {
        _channels = channels;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public Task<ChannelCreatedResult> Handle(CreateChannelCommand command, CancellationToken cancellationToken)
    {
        // 1. Валидация -> ValidationException.
        var errors = _validator.Validate(command);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        // 2. Здесь будет сценарий:
        //    - userId = _currentUser.UserId ?? отказ (401);
        //    - создание Channel с OwnerId = userId (доменные правила в сущности);
        //    - _channels.AddAsync + _unitOfWork.SaveChangesAsync.
        throw new NotImplementedException("Сценарий CreateChannel будет реализован при разработке.");
    }
}
