using Dafter.Domain.Market;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Market.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/market")]
[Authorize]
public sealed class MarketController(IMarketService market) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, CancellationToken ct) =>
        Ok(await market.ListAsync(MemberId, status, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MarketRequest request, CancellationToken ct) =>
        CreatedFrom(await market.CreateAsync(MemberId, request.Title, request.Description, request.Price, request.LendOnly, request.ImageId, ct), "/api/market");

    [HttpPost("{id:guid}/status")]
    public async Task<IActionResult> Status(Guid id, [FromQuery] MarketStatus status, CancellationToken ct) =>
        FromResult(await market.SetStatusAsync(MemberId, IsAdmin, id, status, ct));
}

public sealed record MarketRequest(string Title, string? Description, decimal? Price, bool LendOnly, Guid? ImageId);
