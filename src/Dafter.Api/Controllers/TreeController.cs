using System.Text.Json;
using Dafter.Application.Tree;
using Dafter.Domain.Tree;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Dafter.Application.Tree.Interfaces;

namespace Dafter.Api.Controllers;

[Route("api/tree")]
[Authorize]
public sealed class TreeController(ITreeReader reader, ITreeWriteHandler write, ITreeImportHandler import) : ApiControllerBase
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

    /// <summary>
    /// A save carries only the fields it means to change: the body is read as it arrived, so a
    /// photo save cannot blank the spouse, and a gender save cannot blank the photo.
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Admin")]
    public async Task<IActionResult> Update(Guid id, [FromBody] Dictionary<string, JsonElement> body, CancellationToken ct) =>
        FromResult(await write.UpdateAsync(id, EditFrom(body), ct));

    private static PersonEdit EditFrom(Dictionary<string, JsonElement> body)
    {
        var fields = new Dictionary<string, JsonElement>(body, StringComparer.OrdinalIgnoreCase);
        return new PersonEdit(
            fields.ContainsKey("relation"), Text(fields, "relation"),
            fields.ContainsKey("city"), Text(fields, "city"),
            fields.ContainsKey("note"), Text(fields, "note"),
            fields.ContainsKey("deathYear"), Number(fields, "deathYear"),
            fields.ContainsKey("photoImageId"), ImageId(fields, "photoImageId"),
            fields.ContainsKey("spouseName"), Text(fields, "spouseName"),
            fields.ContainsKey("gender"), Gender(fields, "gender"));
    }

    private static string? Text(Dictionary<string, JsonElement> fields, string name) =>
        fields.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static int? Number(Dictionary<string, JsonElement> fields, string name) =>
        fields.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : null;

    private static Guid? ImageId(Dictionary<string, JsonElement> fields, string name) =>
        Guid.TryParse(Text(fields, name), out var id) ? id : null;

    private static PersonGender? Gender(Dictionary<string, JsonElement> fields, string name) =>
        Enum.TryParse<PersonGender>(Text(fields, name), true, out var gender) ? gender : null;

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
