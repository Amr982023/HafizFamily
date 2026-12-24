using Dafter.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Api.Controllers;

[Route("api/profile")]
[Authorize]
public sealed class ProfileController(IAppDbContext db) : ApiControllerBase
{
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] ProfileRequest request, CancellationToken ct)
    {
        var member = await db.Members.FirstOrDefaultAsync(m => m.Id == MemberId, ct);
        if (member is null) return NotFound();

        member.UpdateProfile(request.Branch, request.Relation, request.BirthDate, request.City);
        member.SetPhone(request.Phone);
        if (request.NumbersOptIn is not null) member.SetNumbersOptIn(request.NumbersOptIn.Value);
        if (request.MapOptIn is not null) member.SetMapOptIn(request.MapOptIn.Value);
        await db.SaveChangesAsync(ct);

        return Ok(new
        {
            member.Id, member.FullName, member.Branch, member.Relation,
            member.BirthDate, member.City, member.Phone,
            member.NumbersOptIn, member.MapOptIn
        });
    }
}

public sealed record ProfileRequest(string? Branch, string? Relation, DateOnly? BirthDate, string? City,
    string? Phone, bool? NumbersOptIn, bool? MapOptIn);
