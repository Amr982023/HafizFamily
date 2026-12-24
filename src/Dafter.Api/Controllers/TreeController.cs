using Dafter.Application.Tree;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dafter.Api.Controllers;

[Route("api/tree")]
[Authorize]
public sealed class TreeController(TreeReader reader, TreeWriteHandler write) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> All(CancellationToken ct) => Ok(await reader.AllAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Person(Guid id, CancellationToken ct)
    {
        var person = await reader.PersonAsync(id, ct);
        return person is null ? NotFound() : Ok(person);
    }

    [HttpPost]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Add([FromBody] PersonRequest request, CancellationToken ct) =>
        CreatedFrom(await write.AddAsync(request.FullName, request.ParentPersonId, request.MemberId, request.BirthYear, request.Relation, request.City, ct), "/api/tree");

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] PersonUpdate request, CancellationToken ct) =>
        FromResult(await write.UpdateAsync(id, request.Relation, request.City, request.Note, request.DeathYear, ct));

    [HttpPost("suggestions")]
    public async Task<IActionResult> Suggest([FromBody] PersonRequest request, CancellationToken ct) =>
        CreatedFrom(await write.SuggestAsync(MemberId, request.ParentPersonId, request, ct), "/api/tree/suggestions");

    [HttpGet("suggestions")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Pending(CancellationToken ct) => Ok(await write.PendingAsync(ct));

    [HttpPost("suggestions/{id:guid}/review")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Review(Guid id, [FromQuery] bool accept, CancellationToken ct) =>
        FromResult(await write.ReviewAsync(MemberId, id, accept, ct));
}

public sealed record PersonRequest(string FullName, Guid? ParentPersonId, Guid? MemberId, int? BirthYear, string? Relation, string? City);
public sealed record PersonUpdate(string? Relation, string? City, string? Note, int? DeathYear);
