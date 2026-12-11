namespace StreamSphere.Application.Features.Users.Commands.RegisterUser;

// Результат регистрации: ID созданного пользователя.
// Пароль сюда не попадает — контракт наружу не раскрывает секреты.
public sealed record UserRegisteredResult(Guid UserId);
