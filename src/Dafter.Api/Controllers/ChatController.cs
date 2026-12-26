using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Chat.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/chat")]
[Authorize]
public sealed class ChatController(IChatService chat) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] DateTimeOffset? before, [FromQuery] int take = 50, CancellationToken ct = default) =>
        Ok(await chat.ListAsync(MemberId, IsAdmin, before, take, ct));

    [HttpPost]
    public async Task<IActionResult> Send([FromBody] SendRequest request, CancellationToken ct) =>
        CreatedFrom(await chat.SendAsync(MemberId, request.Body, request.ReplyToId, ct), "/api/chat");

    [HttpPost("{id:guid}/react")]
    public async Task<IActionResult> React(Guid id, [FromBody] ReactRequest request, CancellationToken ct) =>
        FromResult(await chat.ReactAsync(MemberId, id, request.Emoji, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await chat.DeleteAsync(MemberId, IsAdmin, id, ct));

    [HttpGet("log")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Log(CancellationToken ct) => Ok(await chat.LogAsync(50, ct));
}

public sealed record SendRequest(string Body, Guid? ReplyToId);
public sealed record ReactRequest(string Emoji);
