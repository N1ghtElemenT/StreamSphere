namespace StreamSphere.Application.Features.Users.Commands.RegisterUser;

// Команда регистрации пользователя. Пароль приходит сюда, но никогда
// не возвращается наружу и не попадает в Response — хранение пароля
// (хэширование) это задача Infrastructure/Identity.
public sealed record RegisterUserCommand(
    string Email,
    string DisplayName,
    string Password);
