using Microsoft.AspNetCore.Mvc;
using StreamSphere.Api.Extensions;
using StreamSphere.Application.Features.Subscriptions.Commands.SubscribeToChannel;
using StreamSphere.Application.Features.Subscriptions.Commands.UnsubscribeFromChannel;
using StreamSphere.Application.Features.Subscriptions.Queries.GetSubscriptionStatus;

namespace StreamSphere.Api.Controllers;

// Подписка — ресурс канала: /api/channels/{channelId}/subscription.
[ApiController]
[Route("api/channels/{channelId:guid}/subscription")]
public sealed class SubscriptionsController : ControllerBase
{
    private readonly SubscribeToChannelHandler _subscribe;
    private readonly UnsubscribeFromChannelHandler _unsubscribe;
    private readonly GetSubscriptionStatusHandler _getStatus;

    public SubscriptionsController(
        SubscribeToChannelHandler subscribe,
        UnsubscribeFromChannelHandler unsubscribe,
        GetSubscriptionStatusHandler getStatus)
    {
        _subscribe = subscribe;
        _unsubscribe = unsubscribe;
        _getStatus = getStatus;
    }

    // GET .../subscription — статус подписки текущего пользователя (кнопка на UI).
    [HttpGet]
    public async Task<ActionResult<SubscriptionStatusResponse>> GetStatus(
        Guid channelId,
        CancellationToken cancellationToken)
    {
        var result = await _getStatus.Handle(new GetSubscriptionStatusQuery(channelId), cancellationToken);
        return Ok(result);
    }

    // POST .../subscription — подписка: 204 при успехе, 409 при повторе.
    [HttpPost]
    public async Task<IActionResult> Subscribe(Guid channelId, CancellationToken cancellationToken)
    {
        var result = await _subscribe.Handle(new SubscribeToChannelCommand(channelId), cancellationToken);
        return result.ToHttpResult(this);
    }

    // DELETE .../subscription — отписка: 204 при успехе, 404 если не подписан.
    [HttpDelete]
    public async Task<IActionResult> Unsubscribe(Guid channelId, CancellationToken cancellationToken)
    {
        var result = await _unsubscribe.Handle(new UnsubscribeFromChannelCommand(channelId), cancellationToken);
        return result.ToHttpResult(this);
    }
}
