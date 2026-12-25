using Dafter.Application.Kitchen;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dafter.Api.Controllers;

[Route("api/dishes")]
[Authorize]
public sealed class KitchenController(KitchenReader reader, KitchenArchive archive, AddDishHandler add, VoteDishHandler vote) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? week = null, [FromQuery] int? year = null,
        [FromQuery] int? month = null, [FromQuery] int? day = null, [FromQuery] Guid? memberId = null,
        CancellationToken ct = default)
    {
        var filter = new Dafter.Application.Common.SectionFilter(year, month, day, memberId);
        return Ok(await reader.ListAsync(MemberId,
            filter.IsEmpty ? week ?? AddDishHandler.WeekKeyFor(DateTimeOffset.UtcNow) : null, filter, ct));
    }

    [HttpGet("winner")]
    public async Task<IActionResult> Winner([FromQuery] string? week, CancellationToken ct) =>
        Ok(await reader.WinnerAsync(week ?? AddDishHandler.WeekKeyFor(DateTimeOffset.UtcNow), ct));

    [HttpGet("archive")]
    public async Task<IActionResult> Archive([FromQuery] int weeks = 6, CancellationToken ct = default) =>
        Ok(await archive.WinnersAsync(weeks, ct));

    [HttpPost]
    public async Task<IActionResult> Add([FromBody] DishRequest request, CancellationToken ct) =>
        CreatedFrom(await add.HandleAsync(MemberId, request.Name, request.ImageId, request.Note, ct), "/api/dishes");

    [HttpPost("{id:guid}/vote")]
    public async Task<IActionResult> Vote(Guid id, CancellationToken ct) =>
        FromResult(await vote.HandleAsync(MemberId, id, ct));
}

public sealed record DishRequest(string Name, Guid ImageId, string? Note);
