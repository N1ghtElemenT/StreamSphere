using Microsoft.AspNetCore.Mvc;
using StreamSphere.Application.Common.Results;

namespace StreamSphere.Api.Extensions;

// Превращает Result приложения в HTTP-ответ. Отделяет транспортный слой
// от сценариев: Handler возвращает Result (Unauthorized/NotFound/Forbidden/
// Conflict), а Api решает, какой статус и ProblemDetails уйдут клиенту.
//
// СООТВЕТСТВИЕ СТАТУСОВ (одна таблица на весь проект):
//   ResultStatus.Success    -> 204 (без тела) / 200 (с телом) / 201 (в контроллере)
//   ResultStatus.Unauthorized-> 401  (нет входа: ICurrentUser.UserId == null)
//   ResultStatus.NotFound   -> 404  (ресурса нет)
//   ResultStatus.Forbidden  -> 403  (вход есть, прав нет)
//   ResultStatus.Conflict   -> 409  (конфликт состояния)
//   ResultStatus.Failure    -> 400  (невалидный запрос сценария)
//   ValidationException     -> 400  (GlobalExceptionHandler)
//   DomainRuleException     -> 409  (GlobalExceptionHandler)
//   прочее                  -> 500  (GlobalExceptionHandler, traceId)
public static class ResultExtensions
{
    public static ActionResult ToHttpResult(this Result result, ControllerBase controller)
    {
        return result.Status switch
        {
            ResultStatus.Success => controller.NoContent(),
            ResultStatus.Unauthorized => StatusCode(controller, StatusCodes.Status401Unauthorized, result.Error),
            ResultStatus.NotFound => NotFound(controller, result.Error),
            ResultStatus.Forbidden => StatusCode(controller, StatusCodes.Status403Forbidden, result.Error),
            ResultStatus.Conflict => Conflict(controller, result.Error),
            _ => BadRequest(controller, result.Error)
        };
    }

    public static ActionResult<TValue> ToHttpResult<TValue>(this Result<TValue> result, ControllerBase controller)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(result.Value);
        }

        return result.Status switch
        {
            ResultStatus.Unauthorized => StatusCode(controller, StatusCodes.Status401Unauthorized, result.Error),
            ResultStatus.NotFound => NotFound(controller, result.Error),
            ResultStatus.Forbidden => StatusCode(controller, StatusCodes.Status403Forbidden, result.Error),
            ResultStatus.Conflict => Conflict(controller, result.Error),
            _ => BadRequest(controller, result.Error)
        };
    }

    private static ActionResult NotFound(ControllerBase controller, string? error) =>
        controller.NotFound(Problem(controller, StatusCodes.Status404NotFound, error));

    private static ActionResult Conflict(ControllerBase controller, string? error) =>
        controller.Conflict(Problem(controller, StatusCodes.Status409Conflict, error));

    private static ActionResult BadRequest(ControllerBase controller, string? error) =>
        controller.BadRequest(Problem(controller, StatusCodes.Status400BadRequest, error));

    private static ActionResult StatusCode(ControllerBase controller, int status, string? error) =>
        controller.StatusCode(status, Problem(controller, status, error));

    private static ProblemDetails Problem(ControllerBase controller, int status, string? error) =>
        new()
        {
            Status = status,
            Title = error ?? StatusCodes.Status200OK.ToString(),
            Instance = controller.HttpContext.Request.Path
        };
}
