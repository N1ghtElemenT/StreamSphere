namespace StreamSphere.Application.Features.Comments.Commands.AddComment;

// Валидатор комментария: непустой текст, допустимая длина.
public sealed class AddCommentValidator
{
    public IReadOnlyList<string> Validate(AddCommentCommand command)
    {
        // Макет: правила добавляются при реализации.
        return Array.Empty<string>();
    }
}
