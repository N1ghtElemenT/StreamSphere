namespace StreamSphere.Application.Features.Channels.Commands.CreateChannel;

// Валидатор создания канала: длина названия, недопустимые символы и т.п.
public sealed class CreateChannelValidator
{
    public IReadOnlyList<string> Validate(CreateChannelCommand command)
    {
        // Макет: правила добавляются при реализации.
        return Array.Empty<string>();
    }
}
