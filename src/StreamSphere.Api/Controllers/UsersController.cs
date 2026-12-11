using Microsoft.AspNetCore.Mvc;
using StreamSphere.Api.Extensions;
using StreamSphere.Application.Features.Users.Commands.RegisterUser;
using StreamSphere.Application.Features.Users.Queries.GetUserById;

namespace StreamSphere.Api.Controllers;

// Тонкий контроллер пользователей: регистрация и профиль.
[ApiController]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly RegisterUserHandler _registerUser;
    private readonly GetUserByIdHandler _getUserById;

    public UsersController(
        RegisterUserHandler registerUser,
        GetUserByIdHandler getUserById)
    {
        _registerUser = registerUser;
        _getUserById = getUserById;
    }

    // GET /api/users/{id} — публичный профиль (без чувствительных полей).
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserProfileResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _getUserById.Handle(new GetUserByIdQuery(id), cancellationToken);
        return result.ToHttpResult(this);
    }

    // POST /api/users — регистрация. Пароль уходит в команду, но никогда
    // не возвращается в ответе — контракт ответа это не содержит.
    [HttpPost]
    public async Task<ActionResult<UserRegisteredResult>> Register(
        [FromBody] RegisterUserCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _registerUser.Handle(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.UserId }, result);
    }
}
