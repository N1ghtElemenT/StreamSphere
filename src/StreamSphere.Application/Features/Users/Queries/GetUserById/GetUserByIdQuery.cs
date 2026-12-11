namespace StreamSphere.Application.Features.Users.Queries.GetUserById;

// Query получения профиля пользователя. Только чтение.
public sealed record GetUserByIdQuery(Guid UserId);
