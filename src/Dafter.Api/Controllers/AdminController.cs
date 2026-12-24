using System.Security.Claims;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain.Members;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dafter.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "Admin")]
public sealed class AdminController(IAppDbContext db, ActivateMemberHandler activate) : ControllerBase
{
    [HttpGet("members/pending")]
    public async Task<IActionResult> Pending(CancellationToken ct)
    {
        var pending = await db.Members
            .Where(m => m.Status == MemberStatus.Inactive && m.EmailVerifiedAt != null)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new { m.Id, m.FullName, m.Email, m.CreatedAt })
            .ToListAsync(ct);
        return Ok(pending);
    }

    [HttpPost("members/{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return Unauthorized();
        var result = await activate.HandleAsync(id, actorId, ct);
        return result.Match<IActionResult>(
            Ok,
            error => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Code, detail: error.Message));
    }
}
