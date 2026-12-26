using Dafter.Application.Chat;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/chat")]
[Authorize]
public sealed class ChatController(IChatReader reader, ISendMessageHandler send, IReactToMessageHandler react, IDeleteMessageHandler delete) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] DateTimeOffset? before, [FromQuery] int take = 50, CancellationToken ct = default) =>
        Ok(await reader.ListAsync(MemberId, IsAdmin, before, take, ct));

    [HttpPost]
    public async Task<IActionResult> Send([FromBody] SendRequest request, CancellationToken ct) =>
        CreatedFrom(await send.HandleAsync(MemberId, request.Body, request.ReplyToId, ct), "/api/chat");

    [HttpPost("{id:guid}/react")]
    public async Task<IActionResult> React(Guid id, [FromBody] ReactRequest request, CancellationToken ct) =>
        FromResult(await react.HandleAsync(MemberId, id, request.Emoji, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await delete.HandleAsync(MemberId, IsAdmin, id, ct));

    [HttpGet("log")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Log(CancellationToken ct) => Ok(await delete.LogAsync(50, ct));
}

public sealed record SendRequest(string Body, Guid? ReplyToId);
public sealed record ReactRequest(string Emoji);
