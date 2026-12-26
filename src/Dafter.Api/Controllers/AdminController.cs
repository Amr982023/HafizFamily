using System.Security.Claims;
using Dafter.Application.Admin;
using Dafter.Application.Auth;
using Dafter.Application.Common;
using Dafter.Domain.Members;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Dafter.Application.Admin.Interfaces;

using Dafter.Application.Auth.Interfaces;

namespace Dafter.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "Admin")]
public sealed class AdminController(IAdminMembersReader reader, IActivateMemberHandler activate,
    IRemoveMemberHandler remove, IDeactivateMemberHandler deactivate) : ControllerBase
{
    /// <summary>Everyone waiting at the door, verified or not: the dashboard shows which is which.</summary>
    [HttpGet("members/pending")]
    public async Task<IActionResult> Pending(CancellationToken ct) => Ok(await reader.PendingAsync(ct));

    /// <summary>Everyone who is in, with the day they were let in.</summary>
    [HttpGet("members")]
    public async Task<IActionResult> Active(CancellationToken ct) => Ok(await reader.ActiveAsync(ct));

    /// <summary>Deletes a request that wrote nothing, stops one that did, and says which happened.</summary>
    [HttpPost("members/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
    {
        var result = await remove.HandleAsync(id, ct);
        return result.Match<IActionResult>(
            value => Ok(value),
            error => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Code, detail: error.Message));
    }

    [HttpPost("members/{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var result = await deactivate.HandleAsync(id, ct);
        return result.Match<IActionResult>(
            value => Ok(value),
            error => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Code, detail: error.Message));
    }

    [HttpPost("members/{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return Unauthorized();
        var result = await activate.HandleAsync(id, actorId, ct);
        return result.Match<IActionResult>(
            value => Ok(value),
            error => Problem(statusCode: StatusCodes.Status400BadRequest, title: error.Code, detail: error.Message));
    }
}
