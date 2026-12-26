using Dafter.Application.Engagement;
using Dafter.Domain.Feed;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Engagement.Interfaces;

namespace Dafter.Api.Controllers;

/// <summary>
/// The same three things — like, see who liked, read and write comments — hang off a dish and off a
/// memory exactly as they do off a post. One handler, one table, three routes.
/// </summary>
[Route("api/dishes")]
[Authorize]
public sealed class DishEngagementController(IEngagementHandler engagement) : ApiControllerBase
{
    [HttpGet("{id:guid}/comments")]
    public async Task<IActionResult> Comments(Guid id, CancellationToken ct) =>
        Ok(await engagement.CommentsAsync(EngagementTarget.Dish, id, ct));

    [HttpPost("{id:guid}/comments")]
    public async Task<IActionResult> Comment(Guid id, [FromBody] CommentRequest request, CancellationToken ct) =>
        CreatedFrom(await engagement.AddCommentAsync(EngagementTarget.Dish, id, MemberId, request.Body, ct), "/api/dishes");

    [HttpGet("{id:guid}/reactions")]
    public async Task<IActionResult> Reactors(Guid id, CancellationToken ct) =>
        Ok(await engagement.ReactorsAsync(EngagementTarget.Dish, id, ct));

    [HttpPost("{id:guid}/like")]
    public async Task<IActionResult> Like(Guid id, [FromQuery] string kind = "like", CancellationToken ct = default) =>
        FromResult(await engagement.ToggleReactionAsync(EngagementTarget.Dish, id, MemberId, kind, ct));
}

[Route("api/memories")]
[Authorize]
public sealed class MemoryEngagementController(IEngagementHandler engagement) : ApiControllerBase
{
    [HttpGet("{id:guid}/comments")]
    public async Task<IActionResult> Comments(Guid id, CancellationToken ct) =>
        Ok(await engagement.CommentsAsync(EngagementTarget.Memory, id, ct));

    [HttpPost("{id:guid}/comments")]
    public async Task<IActionResult> Comment(Guid id, [FromBody] CommentRequest request, CancellationToken ct) =>
        CreatedFrom(await engagement.AddCommentAsync(EngagementTarget.Memory, id, MemberId, request.Body, ct), "/api/memories");

    [HttpGet("{id:guid}/reactions")]
    public async Task<IActionResult> Reactors(Guid id, CancellationToken ct) =>
        Ok(await engagement.ReactorsAsync(EngagementTarget.Memory, id, ct));

    [HttpPost("{id:guid}/like")]
    public async Task<IActionResult> Like(Guid id, [FromQuery] string kind = "like", CancellationToken ct = default) =>
        FromResult(await engagement.ToggleReactionAsync(EngagementTarget.Memory, id, MemberId, kind, ct));
}

/// <summary>The member list that fills the shared filter chips on every section, and the one
/// place a birthday is set from outside the profile page.</summary>
[Route("api/members")]
[Authorize]
public sealed class MembersController(IMemberChoices choices, Dafter.Application.Members.SetBirthdayHandler birthdays)
    : ApiControllerBase
{
    [HttpGet("choices")]
    public async Task<IActionResult> Choices(CancellationToken ct) => Ok(await choices.ActiveAsync(ct));

    /// <summary>Writes the member's own birth date, the field the profile page edits. No event.</summary>
    [HttpPut("{id:guid}/birthday")]
    public async Task<IActionResult> SetBirthday(Guid id, [FromBody] BirthdayRequest request, CancellationToken ct) =>
        FromResult(await birthdays.HandleAsync(id, request.BirthDate, ct));
}

public sealed record BirthdayRequest(DateOnly? BirthDate);
