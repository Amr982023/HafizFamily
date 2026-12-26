using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Notifications.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(INotificationsService notifications) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Feed([FromQuery] int take = 20, CancellationToken ct = default) =>
        Ok(await notifications.FeedAsync(MemberId, take, ct));

    [HttpPost("seen")]
    public async Task<IActionResult> MarkSeen(CancellationToken ct) =>
        FromResult(await notifications.MarkSeenAsync(MemberId, ct));
}
