namespace StreamSphere.Application.Common.Results;

// Лёгкий Result вместо исключений для ожидаемых отказов сценария
// (ресурс не найден, нет прав, конфликт состояния). Общий компонент всех Features,
// поэтому лежит в Common. Ошибки валидации и непредвиденные случаи — исключения,
// которые обрабатывает GlobalExceptionHandler в Api.
public class Result
{
    protected Result(ResultStatus status, string? error)
    {
        Status = status;
        Error = error;
    }

    public ResultStatus Status { get; }

    public string? Error { get; }

    public bool IsSuccess => Status == ResultStatus.Success;

    public static Result Success() => new(ResultStatus.Success, null);

    public static Result NotFound(string error = "Resource not found.") =>
        new(ResultStatus.NotFound, error);

    public static Result Forbidden(string error = "Access denied.") =>
        new(ResultStatus.Forbidden, error);

    // Нет идентичности: ICurrentUser.UserId == null. 401 — «сначала войдите».
    public static Result Unauthorized(string error = "Authentication required.") =>
        new(ResultStatus.Unauthorized, error);

    public static Result Conflict(string error = "Operation conflicts with current state.") =>
        new(ResultStatus.Conflict, error);

    public static Result Failure(string error) => new(ResultStatus.Failure, error);
}

// Результат сценария с полезной нагрузкой (созданный объект, детали страницы).
// Value гарантированно заполнен только при Status == Success.
public sealed class Result<T> : Result
{
    private Result(ResultStatus status, T? value, string? error) : base(status, error)
    {
        Value = value;
    }

    public T? Value { get; }

    public static Result<T> Success(T value) => new(ResultStatus.Success, value, null);

    public new static Result<T> NotFound(string error = "Resource not found.") =>
        new(ResultStatus.NotFound, default, error);

    public new static Result<T> Forbidden(string error = "Access denied.") =>
        new(ResultStatus.Forbidden, default, error);

    public new static Result<T> Unauthorized(string error = "Authentication required.") =>
        new(ResultStatus.Unauthorized, default, error);

    public new static Result<T> Conflict(string error = "Operation conflicts with current state.") =>
        new(ResultStatus.Conflict, default, error);

    public new static Result<T> Failure(string error) => new(ResultStatus.Failure, default, error);
}
