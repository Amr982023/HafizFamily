using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Kitchen;
using Dafter.Application.Kitchen.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/dishes")]
[Authorize]
public sealed class KitchenController(IKitchenService kitchen) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? week = null, [FromQuery] int? year = null,
        [FromQuery] int? month = null, [FromQuery] int? day = null, [FromQuery] Guid? memberId = null,
        CancellationToken ct = default)
    {
        var filter = new Dafter.Application.Common.SectionFilter(year, month, day, memberId);
        return Ok(await kitchen.ListAsync(MemberId,
            filter.IsEmpty ? week ?? KitchenService.WeekKeyFor(DateTimeOffset.UtcNow) : null, filter, ct));
    }

    [HttpGet("winner")]
    public async Task<IActionResult> Winner([FromQuery] string? week, CancellationToken ct) =>
        Ok(await kitchen.WinnerAsync(week ?? KitchenService.WeekKeyFor(DateTimeOffset.UtcNow), ct));

    [HttpGet("archive")]
    public async Task<IActionResult> Archive([FromQuery] int weeks = 6, CancellationToken ct = default) =>
        Ok(await kitchen.ArchiveAsync(weeks, ct));

    [HttpPost]
    public async Task<IActionResult> Add([FromBody] DishRequest request, CancellationToken ct) =>
        CreatedFrom(await kitchen.AddDishAsync(MemberId, request.Name, request.ImageId, request.Note, ct), "/api/dishes");

    [HttpPost("{id:guid}/vote")]
    public async Task<IActionResult> Vote(Guid id, CancellationToken ct) =>
        FromResult(await kitchen.VoteAsync(MemberId, id, ct));
}

public sealed record DishRequest(string Name, Guid ImageId, string? Note);
