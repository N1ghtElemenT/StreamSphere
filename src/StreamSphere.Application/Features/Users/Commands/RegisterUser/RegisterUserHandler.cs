using StreamSphere.Application.Abstractions.Persistence;
using StreamSphere.Application.Common.Exceptions;

namespace StreamSphere.Application.Features.Users.Commands.RegisterUser;

// Handler регистрации. Координирует: валидацию, проверку уникальности email
// через IUserRepository, хэширование пароля (портовая операция Identity)
// и сохранение через IUnitOfWork. Тело — макет без реализации.
public sealed class RegisterUserHandler
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly RegisterUserValidator _validator;

    public RegisterUserHandler(
        IUserRepository users,
        IUnitOfWork unitOfWork,
        RegisterUserValidator validator)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public Task<UserRegisteredResult> Handle(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        // 1. Валидация -> ValidationException при ошибках.
        var errors = _validator.Validate(command);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        // 2. Здесь будет сценарий:
        //    - нормализация email в Value Object EmailAddress;
        //    - проверка, что email не занят (иначе конфликт — Result/исключение);
        //    - хэширование пароля и создание User;
        //    - _users.AddAsync + _unitOfWork.SaveChangesAsync.
        throw new NotImplementedException("Сценарий RegisterUser будет реализован при разработке.");
    }
}
