using Dafter.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

using Dafter.Application.Feed;
using Dafter.Application.Feed.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/posts")]
[Authorize]
[EnableRateLimiting("write")]
public sealed class FeedController(IFeedService feed) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int take = 20, [FromQuery] DateTimeOffset? before = null,
        [FromQuery] int? year = null, [FromQuery] int? month = null, [FromQuery] int? day = null,
        [FromQuery] Guid? memberId = null, CancellationToken ct = default) =>
        Ok(await feed.ListAsync(MemberId, take, before, new SectionFilter(year, month, day, memberId), ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePostRequest request, CancellationToken ct) =>
        CreatedFrom(await feed.CreatePostAsync(MemberId, request, ct), "/api/posts");

    [HttpPost("{id:guid}/react")]
    public async Task<IActionResult> React(Guid id, [FromQuery] string kind = "like", CancellationToken ct = default) =>
        FromResult(await feed.ReactAsync(MemberId, Domain.Feed.ReactionTarget.Post, id, kind, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await feed.DeletePostAsync(MemberId, IsAdmin, id, ct));
}
