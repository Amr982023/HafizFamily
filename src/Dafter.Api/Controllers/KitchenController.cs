using Dafter.Application.Kitchen;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dafter.Api.Controllers;

[Route("api/dishes")]
[Authorize]
public sealed class KitchenController(KitchenReader reader, AddDishHandler add, VoteDishHandler vote) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? week, CancellationToken ct) =>
        Ok(await reader.ListAsync(MemberId, week ?? AddDishHandler.WeekKeyFor(DateTimeOffset.UtcNow), ct));

    [HttpGet("winner")]
    public async Task<IActionResult> Winner([FromQuery] string? week, CancellationToken ct) =>
        Ok(await reader.WinnerAsync(week ?? AddDishHandler.WeekKeyFor(DateTimeOffset.UtcNow), ct));

    [HttpPost]
    public async Task<IActionResult> Add([FromBody] DishRequest request, CancellationToken ct) =>
        CreatedFrom(await add.HandleAsync(MemberId, request.Name, request.ImageId, request.Note, ct), "/api/dishes");

    [HttpPost("{id:guid}/vote")]
    public async Task<IActionResult> Vote(Guid id, CancellationToken ct) =>
        FromResult(await vote.HandleAsync(MemberId, id, ct));
}

public sealed record DishRequest(string Name, Guid ImageId, string? Note);
