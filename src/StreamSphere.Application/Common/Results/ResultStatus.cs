namespace StreamSphere.Application.Common.Results;

// Статус результата use case. Контроллер превращает его в HTTP-статус:
// Success → 200/204, Unauthorized → 401, NotFound → 404, Forbidden → 403,
// Conflict → 409, Failure → 400 (см. Api/Extensions/ResultExtensions).
// Живёт в Application, потому что это язык результатов сценариев, а не HTTP.
public enum ResultStatus
{
    Success = 0,
    NotFound = 1,
    Forbidden = 2,
    Conflict = 3,
    Failure = 4,

    // «Вы не аутентифицированы» — отдельно от Forbidden («вы аутентифицированы,
    // но вам нельзя»). 401 vs 403: разница важна для клиентов и для OAuth.
    Unauthorized = 5
}
