using Dafter.Application.Memories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Memories.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/memories")]
[Authorize]
public sealed class MemoriesController(IMemoryReader reader, ICreateMemoryHandler create, IEditMemoryHandler edit,
    IGuessGameHandler games, IAddVoiceStoryHandler stories) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? year, [FromQuery] int? month, [FromQuery] int? day, CancellationToken ct) =>
        Ok(await reader.ListAsync(MemberId, year, month, day, ct));

    [HttpGet("archive")]
    public async Task<IActionResult> Archive(CancellationToken ct) => Ok(await reader.ArchiveAsync(ct));

    [HttpGet("years")]
    public async Task<IActionResult> Years(CancellationToken ct) => Ok(await reader.YearsAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MemoryRequest request, CancellationToken ct) =>
        CreatedFrom(await create.HandleAsync(MemberId, request.Year, request.Month, request.Day, request.Title, request.Body, request.ImageIds, ct), "/api/memories");

    /// <summary>The writer of the memory, or the admin. The photo set sent replaces the old one.</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, [FromBody] MemoryRequest request, CancellationToken ct) =>
        FromResult(await edit.HandleAsync(MemberId, IsAdmin, id, request.Year, request.Month, request.Day, request.Title, request.Body, request.ImageIds, request.CoverImageId, ct));

    [HttpGet("games")]
    public async Task<IActionResult> Games(CancellationToken ct) => Ok(await reader.GamesAsync(MemberId, ct));

    [HttpPost("games")]
    public async Task<IActionResult> OpenGame([FromBody] GameRequest request, CancellationToken ct) =>
        CreatedFrom(await games.OpenAsync(MemberId, request.ImageId, request.Hint, ct), "/api/memories/games");

    [HttpPost("games/{id:guid}/guess")]
    public async Task<IActionResult> Guess(Guid id, [FromBody] GuessRequest request, CancellationToken ct) =>
        FromResult(await games.GuessAsync(MemberId, id, request.Text, ct));

    [HttpPost("games/{id:guid}/reveal")]
    public async Task<IActionResult> Reveal(Guid id, [FromBody] GuessRequest request, CancellationToken ct) =>
        FromResult(await games.RevealAsync(MemberId, IsAdmin, id, request.Text, ct));

    [HttpGet("stories")]
    public async Task<IActionResult> Stories(CancellationToken ct) => Ok(await reader.StoriesAsync(ct));

    [HttpPost("stories")]
    public async Task<IActionResult> AddStory([FromBody] StoryRequest request, CancellationToken ct) =>
        CreatedFrom(await stories.HandleAsync(MemberId, request.WeekKey, request.Title, request.AudioId, request.DurationSeconds, ct), "/api/memories/stories");
}

public sealed record MemoryRequest(int Year, int? Month, int? Day, string Title, string Body,
    IReadOnlyList<Guid>? ImageIds, Guid? CoverImageId = null);
public sealed record GameRequest(Guid ImageId, string? Hint);
public sealed record GuessRequest(string Text);
public sealed record StoryRequest(string WeekKey, string Title, Guid AudioId, int DurationSeconds);
