using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Memories.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/memories")]
[Authorize]
public sealed class MemoriesController(IMemoriesService memories) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? year, [FromQuery] int? month, [FromQuery] int? day, CancellationToken ct) =>
        Ok(await memories.ListAsync(MemberId, year, month, day, ct));

    [HttpGet("archive")]
    public async Task<IActionResult> Archive(CancellationToken ct) => Ok(await memories.ArchiveAsync(ct));

    [HttpGet("years")]
    public async Task<IActionResult> Years(CancellationToken ct) => Ok(await memories.YearsAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MemoryRequest request, CancellationToken ct) =>
        CreatedFrom(await memories.CreateAsync(MemberId, request.Year, request.Month, request.Day, request.Title, request.Body, request.ImageIds, request.VideoIds, ct), "/api/memories");

    /// <summary>The writer of the memory, or the admin. The photo set sent replaces the old one.</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, [FromBody] MemoryRequest request, CancellationToken ct) =>
        FromResult(await memories.EditAsync(MemberId, IsAdmin, id, request.Year, request.Month, request.Day, request.Title, request.Body, request.ImageIds, request.VideoIds, request.CoverImageId, ct));

    /// <summary>Anyone in the family can put more photos on a memory; the words stay with the writer.</summary>
    [HttpPost("{id:guid}/images")]
    public async Task<IActionResult> AddImages(Guid id, [FromBody] AddMemoryImagesRequest request, CancellationToken ct) =>
        FromResult(await memories.AddImagesAsync(id, request.ImageIds, ct));

    /// <summary>Anyone in the family can put a video on a memory, under the same rule as the photos.</summary>
    [HttpPost("{id:guid}/videos")]
    public async Task<IActionResult> AddVideos(Guid id, [FromBody] AddMemoryVideosRequest request, CancellationToken ct) =>
        FromResult(await memories.AddVideosAsync(id, request.VideoIds, ct));

    [HttpGet("games")]
    public async Task<IActionResult> Games(CancellationToken ct) => Ok(await memories.GamesAsync(MemberId, ct));

    [HttpPost("games")]
    public async Task<IActionResult> OpenGame([FromBody] GameRequest request, CancellationToken ct) =>
        CreatedFrom(await memories.OpenGameAsync(MemberId, request.ImageId, request.Hint, ct), "/api/memories/games");

    [HttpPost("games/{id:guid}/guess")]
    public async Task<IActionResult> Guess(Guid id, [FromBody] GuessRequest request, CancellationToken ct) =>
        FromResult(await memories.GuessAsync(MemberId, id, request.Text, ct));

    [HttpPost("games/{id:guid}/reveal")]
    public async Task<IActionResult> Reveal(Guid id, [FromBody] GuessRequest request, CancellationToken ct) =>
        FromResult(await memories.RevealAsync(MemberId, IsAdmin, id, request.Text, ct));

    [HttpGet("stories")]
    public async Task<IActionResult> Stories(CancellationToken ct) => Ok(await memories.StoriesAsync(ct));

    [HttpPost("stories")]
    public async Task<IActionResult> AddStory([FromBody] StoryRequest request, CancellationToken ct) =>
        CreatedFrom(await memories.AddStoryAsync(MemberId, request.WeekKey, request.Title, request.AudioId, request.DurationSeconds, ct), "/api/memories/stories");
}

public sealed record MemoryRequest(int Year, int? Month, int? Day, string Title, string Body,
    IReadOnlyList<Guid>? ImageIds, IReadOnlyList<Guid>? VideoIds, Guid? CoverImageId = null);
public sealed record AddMemoryImagesRequest(IReadOnlyList<Guid> ImageIds);
public sealed record AddMemoryVideosRequest(IReadOnlyList<Guid> VideoIds);
public sealed record GameRequest(Guid ImageId, string? Hint);
public sealed record GuessRequest(string Text);
public sealed record StoryRequest(string WeekKey, string Title, Guid AudioId, int DurationSeconds);
