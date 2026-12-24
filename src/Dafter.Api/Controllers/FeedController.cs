using Dafter.Application.Feed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Dafter.Api.Controllers;

[Route("api/posts")]
[Authorize]
[EnableRateLimiting("write")]
public sealed class FeedController(
    FeedReader reader, CreatePostHandler create, AddCommentHandler comment,
    ReactHandler react, DeletePostHandler delete) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int take = 20, [FromQuery] DateTimeOffset? before = null, CancellationToken ct = default) =>
        Ok(await reader.ListAsync(MemberId, take, before, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePostRequest request, CancellationToken ct) =>
        CreatedFrom(await create.HandleAsync(MemberId, request, ct), "/api/posts");

    [HttpPost("{id:guid}/comments")]
    public async Task<IActionResult> Comment(Guid id, [FromBody] CommentRequest request, CancellationToken ct) =>
        CreatedFrom(await comment.HandleAsync(MemberId, id, request.Body, ct), "/api/posts");

    [HttpPost("{id:guid}/react")]
    public async Task<IActionResult> React(Guid id, [FromQuery] string kind = "like", CancellationToken ct = default) =>
        FromResult(await react.HandleAsync(MemberId, Domain.Feed.ReactionTarget.Post, id, kind, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await delete.HandleAsync(MemberId, IsAdmin, id, ct));
}

public sealed record CommentRequest(string Body);
