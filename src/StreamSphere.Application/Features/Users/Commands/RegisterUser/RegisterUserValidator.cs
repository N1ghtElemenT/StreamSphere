using StreamSphere.Domain.Users;

namespace StreamSphere.Application.Features.Users.Commands.RegisterUser;

// Валидатор регистрации: формат email, длина пароля, непустое имя.
// Обычный класс без интерфейса — заменять ему нечего; тестируется напрямую.
//
// Это ВХОДНАЯ валидация («что допустимо прислать»), а не бизнес-правило:
// «не занят ли email» уже бизнес-проверка — её делает Handler через
// IUserRepository (результат -> Result.Conflict -> 409).
// Нарушение здесь -> ValidationException -> GlobalExceptionHandler -> HTTP 400.
public sealed class RegisterUserValidator
{
    public const int MinPasswordLength = 8;

    public IReadOnlyList<string> Validate(RegisterUserCommand command)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(command.Email))
        {
            errors.Add("Email is required.");
        }
        else if (!command.Email.Contains('@') || !command.Email.Contains('.'))
        {
            // Намеренно простая проверка формата: точный RFC-формат —
            // избыточен, а нормализация всё равно выполняется в EmailAddress (VO).
            errors.Add("Email format is invalid.");
        }

        if (string.IsNullOrWhiteSpace(command.DisplayName))
        {
            errors.Add("Display name is required.");
        }
        else if (command.DisplayName.Trim().Length > User.DisplayNameMaxLength)
        {
            errors.Add($"Display name must be {User.DisplayNameMaxLength} characters or fewer.");
        }

        if (string.IsNullOrEmpty(command.Password) || command.Password.Length < MinPasswordLength)
        {
            errors.Add($"Password must be at least {MinPasswordLength} characters.");
        }

        return errors;
    }
}
