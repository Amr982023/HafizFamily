using Dafter.Application.Common;
using Dafter.Application.Engagement;
using Dafter.Application.Feed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using Dafter.Application.Engagement.Interfaces;

using Dafter.Application.Feed.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/posts")]
[Authorize]
[EnableRateLimiting("write")]
public sealed class FeedController(
    IFeedReader reader, ICreatePostHandler create, IEngagementHandler engagement,
    IReactHandler react, IDeletePostHandler delete) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int take = 20, [FromQuery] DateTimeOffset? before = null,
        [FromQuery] int? year = null, [FromQuery] int? month = null, [FromQuery] int? day = null,
        [FromQuery] Guid? memberId = null, CancellationToken ct = default) =>
        Ok(await reader.ListAsync(MemberId, take, before, new SectionFilter(year, month, day, memberId), ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePostRequest request, CancellationToken ct) =>
        CreatedFrom(await create.HandleAsync(MemberId, request, ct), "/api/posts");

    [HttpGet("{id:guid}/comments")]
    public async Task<IActionResult> Comments(Guid id, CancellationToken ct) =>
        Ok(await engagement.CommentsAsync(Domain.Feed.EngagementTarget.Post, id, ct));

    [HttpPost("{id:guid}/comments")]
    public async Task<IActionResult> Comment(Guid id, [FromBody] CommentRequest request, CancellationToken ct) =>
        CreatedFrom(await engagement.AddCommentAsync(Domain.Feed.EngagementTarget.Post, id, MemberId, request.Body, ct), "/api/posts");

    [HttpGet("{id:guid}/reactions")]
    public async Task<IActionResult> Reactors(Guid id, CancellationToken ct) =>
        Ok(await engagement.ReactorsAsync(Domain.Feed.EngagementTarget.Post, id, ct));

    [HttpPost("{id:guid}/react")]
    public async Task<IActionResult> React(Guid id, [FromQuery] string kind = "like", CancellationToken ct = default) =>
        FromResult(await react.HandleAsync(MemberId, Domain.Feed.ReactionTarget.Post, id, kind, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await delete.HandleAsync(MemberId, IsAdmin, id, ct));
}

public sealed record CommentRequest(string Body);
