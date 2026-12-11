namespace StreamSphere.Api.Contracts.Comments;

// HTTP-контракт добавления комментария: тело содержит только текст,
// потому что VideoId приходит из route, а AuthorId берётся из токена.
// Без этого контракта пришлось бы дублировать VideoId в теле и route.
public sealed class AddCommentRequest
{
    public string Text { get; init; } = string.Empty;
}
