using Dafter.Application.Tree;
using Dafter.Domain.Tree;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dafter.Api.Controllers;

[Route("api/tree")]
[Authorize]
public sealed class TreeController(TreeReader reader, TreeWriteHandler write, TreeImportHandler import) : ApiControllerBase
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
        CreatedFrom(await write.AddAsync(request.FullName, request.ParentPersonId, request.MemberId, request.BirthYear, request.Relation, request.City, request.SpouseName, request.Gender, ct), "/api/tree");

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] PersonUpdate request, CancellationToken ct) =>
        FromResult(await write.UpdateAsync(id, request.Relation, request.City, request.Note, request.DeathYear, request.PhotoImageId, request.SpouseName, request.Gender, ct));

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

    /// <summary>Loads a dictated family in one go. Dry run by default in the site; the body decides.</summary>
    [HttpPost("import")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Import([FromBody] TreeImportRequest request, CancellationToken ct)
    {
        var outcome = await import.HandleAsync(request, ct);
        if (outcome.Result is { } result) return Ok(result);

        return Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "tree.import_invalid",
            detail: "الملف فيه سطور محتاجة تصليح، ومفيش حاجة اتكتبت.",
            extensions: new Dictionary<string, object?> { ["problems"] = outcome.Problems });
    }
}

public sealed record PersonRequest(string FullName, Guid? ParentPersonId, Guid? MemberId, int? BirthYear, string? Relation, string? City, string? SpouseName, PersonGender? Gender);
public sealed record PersonUpdate(string? Relation, string? City, string? Note, int? DeathYear, Guid? PhotoImageId, string? SpouseName, PersonGender? Gender);
