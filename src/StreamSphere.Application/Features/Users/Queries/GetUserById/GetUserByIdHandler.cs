using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Application.Features.Users.Queries.GetUserById;

// Хендлер профиля: читает через IUserRepository и проецирует в UserProfileResponse.
public sealed class GetUserByIdHandler
{
    private readonly IUserRepository _users;

    public GetUserByIdHandler(IUserRepository users)
    {
        _users = users;
    }

    public Task<Result<UserProfileResponse>> Handle(GetUserByIdQuery query, CancellationToken cancellationToken)
    {
        // Здесь будет сценарий:
        //    - user = await _users.GetByIdAsync(query.UserId);
        //    - if (user is null) return Result<UserProfileResponse>.NotFound();
        //    - проекция в UserProfileResponse.
        throw new NotImplementedException("Сценарий GetUserById будет реализован при разработке.");
    }
}
