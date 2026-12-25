using System.Globalization;
using System.Text.Json;
using Dafter.Application.Common;
using Dafter.Domain.Members;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Api.Controllers;

[Route("api/profile")]
[Authorize]
public sealed class ProfileController(IAppDbContext db) : ApiControllerBase
{
    /// <summary>
    /// A save carries only the fields it means to change: the body is read as it arrived, so
    /// showing your number cannot blank your birthday, and a birthday cannot blank your city.
    /// </summary>
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] Dictionary<string, JsonElement> body, CancellationToken ct)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == MemberId, ct);
        if (member is null) return NotFound();

        var fields = new Dictionary<string, JsonElement>(body, StringComparer.OrdinalIgnoreCase);

        member.Apply(new ProfileEdit(
            fields.ContainsKey("branch"), Text(fields, "branch"),
            fields.ContainsKey("relation"), Text(fields, "relation"),
            fields.ContainsKey("birthDate"), Date(fields, "birthDate"),
            fields.ContainsKey("city"), Text(fields, "city")));

        if (fields.ContainsKey("phone")) member.SetPhone(Text(fields, "phone"));
        if (Flag(fields, "numbersOptIn") is { } numbers) member.SetNumbersOptIn(numbers);
        if (Flag(fields, "mapOptIn") is { } map) member.SetMapOptIn(map);
        await db.SaveChangesAsync(ct);

        return Ok(new
        {
            member.Id, member.FullName, member.Branch, member.Relation,
            member.BirthDate, member.City, member.Phone,
            member.NumbersOptIn, member.MapOptIn
        });
    }

    private static string? Text(Dictionary<string, JsonElement> fields, string name) =>
        fields.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static DateOnly? Date(Dictionary<string, JsonElement> fields, string name)
    {
        var text = Text(fields, name);
        if (string.IsNullOrWhiteSpace(text)) return null;
        return DateOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    }

    private static bool? Flag(Dictionary<string, JsonElement> fields, string name) =>
        fields.TryGetValue(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;
}
