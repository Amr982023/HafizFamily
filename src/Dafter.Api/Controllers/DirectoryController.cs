using Dafter.Application.Directory;
using Dafter.Domain.Directory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Directory.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/directory")]
[Authorize]
public sealed class DirectoryController(IDirectoryReader reader, ITrustWriteHandler write) : ApiControllerBase
{
    [HttpGet("numbers")]
    public async Task<IActionResult> Numbers([FromQuery] Guid? memberId = null, CancellationToken ct = default) =>
        Ok(await reader.NumbersAsync(IsAdmin, memberId, ct));

    [HttpGet("trust")]
    public async Task<IActionResult> Trust([FromQuery] string? category, CancellationToken ct) => Ok(await reader.TrustAsync(category, ct));

    [HttpPost("trust")]
    public async Task<IActionResult> AddTrust([FromBody] TrustRequest request, CancellationToken ct) =>
        CreatedFrom(await write.CreateAsync(MemberId, request.Category, request.Name, request.Area, request.Phone, request.Note, ct), "/api/directory/trust");

    [HttpGet("map")]
    public async Task<IActionResult> Map(CancellationToken ct) => Ok(await reader.MapAsync(ct));
}

public sealed record TrustRequest(TrustCategory Category, string Name, string? Area, string? Phone, string? Note);
